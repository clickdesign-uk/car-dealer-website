/* Car Dealer Website - admin behaviour (lists, ordering, photos, dashboard). Loaded after site.js on admin pages. */
(function () {
    'use strict';
    const ALLOWED = ['image/jpeg', 'image/png', 'image/webp'];
    const MAX_BYTES = 10 * 1024 * 1024; // PhotoStorage.MaxFileBytes
    const MAX_MB = MAX_BYTES / 1024 / 1024;

    // ---------- Small helpers ----------
    const escapeHtml = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const formatBytes = b => b >= 1024 * 1024 ? `${(b / 1024 / 1024).toFixed(1)} MB` : `${Math.max(1, Math.round(b / 1024))} KB`;
    const token = () => document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    function toast(message, type = 'success', ms = 3500) {
        let stack = document.querySelector('.toast-stack');
        if (!stack) { stack = document.createElement('div'); stack.className = 'toast-stack'; document.body.appendChild(stack); }
        const el = document.createElement('div');
        el.className = 'sm-toast ' + type;
        el.setAttribute('role', type === 'error' ? 'alert' : 'status');
        el.innerHTML = `<i class="bi ${type === 'error' ? 'bi-exclamation-octagon-fill text-danger' : 'bi-check-circle-fill text-success'}"></i><div>${escapeHtml(message)}</div>`;
        stack.appendChild(el);
        setTimeout(() => el.remove(), ms);
    }

    async function postJson(url, data) {
        try {
            return await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token() },
                body: JSON.stringify(data)
            });
        } catch { return { ok: false }; }
    }

    /** Reads an image file's pixel size without uploading it. */
    function imageDimensions(file) {
        return new Promise(resolve => {
            const url = URL.createObjectURL(file);
            const img = new Image();
            img.onload = () => resolve({ w: img.naturalWidth, h: img.naturalHeight, url });
            img.onerror = () => resolve({ w: 0, h: 0, url });
            img.src = url;
        });
    }

    // ---------- Sidebar: Escape closes the menu sheet ----------
    document.addEventListener('keydown', e => { if (e.key === 'Escape') document.body.classList.remove('sidebar-open'); });

    // ---------- "Are you sure?" window for forms with data-confirm (_ConfirmModal.cshtml) ----------
    // Capture phase: runs before the "Please wait..." handler in site.js.
    document.addEventListener('submit', e => {
        const form = e.target, modalEl = document.getElementById('confirmModal');
        if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || !modalEl) return;
        if (form.dataset.confirmed) { delete form.dataset.confirmed; return; }
        e.preventDefault();
        const submitter = e.submitter;
        const style = form.dataset.confirmStyle || 'danger';
        modalEl.querySelector('.modal-title').textContent = form.dataset.confirmTitle || 'Please confirm';
        modalEl.querySelector('#confirmText').textContent = form.dataset.confirm;
        modalEl.querySelector('[data-confirm-icon]').className = 'confirm-icon ' + style;
        const yes = modalEl.querySelector('[data-confirm-yes]');
        yes.className = 'btn btn-' + style;
        yes.textContent = form.dataset.confirmOk || 'Confirm';
        let confirmed = false;
        const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        yes.onclick = () => { confirmed = true; modal.hide(); };
        modalEl.addEventListener('hidden.bs.modal', () => {
            if (confirmed) { form.dataset.confirmed = '1'; form.requestSubmit(submitter); }
            else submitter?.focus();
        }, { once: true });
        modal.show();
    }, true);

    // ---------- Validation problems found in the browser are also listed at the top of the page ----------
    function initErrorSummary() {
        const box = document.querySelector('#formErrors [data-valmsg-summary]');
        if (!box) return;
        const show = () => box.scrollIntoView({ block: 'center', behavior: 'smooth' });
        if (box.classList.contains('validation-summary-errors')) show();
        if (!window.jQuery) return;
        document.querySelectorAll('.admin-content form').forEach(form => jQuery(form).on('invalid-form.validate', (e, validator) => {
            const messages = [...new Set(validator.errorList.map(x => x.message))];
            box.querySelector('ul').replaceChildren(...messages.map(m => Object.assign(document.createElement('li'), { textContent: m })));
            box.classList.toggle('validation-summary-errors', messages.length > 0);
            box.classList.toggle('validation-summary-valid', messages.length === 0);
            setTimeout(show, 0); // after jquery.validate has focused the first field
        }));
    }

    // ---------- Opening hours editor: closed days have no times ----------
    function initHoursEditor() {
        document.querySelectorAll('[data-hours-editor]').forEach(editor => {
            const show = editor.querySelector('[data-hours-show]');
            const rows = [...editor.querySelectorAll('[data-hours-row]')];
            const times = row => [...row.querySelectorAll('input[type=time]')];
            const sync = () => {
                editor.querySelector('[data-hours-days]').hidden = !show.checked;
                editor.querySelector('[data-hours-off]').hidden = show.checked;
                rows.forEach(row => {
                    const open = row.querySelector('[data-hours-open]').checked;
                    row.querySelector('[data-hours-times]').hidden = !open;
                    row.querySelector('[data-hours-closed]').hidden = open;
                });
            };
            editor.addEventListener('change', sync);
            editor.querySelector('[data-hours-copy]').addEventListener('click', () => {
                rows.slice(1, 5).forEach(row => {
                    row.querySelector('[data-hours-open]').checked = rows[0].querySelector('[data-hours-open]').checked;
                    times(row).forEach((input, i) => { input.value = times(rows[0])[i].value; });
                });
                sync();
            });
            sync();
        });
    }

    // ---------- Selects that submit their form when changed (sort, page size, filters) ----------
    document.addEventListener('change', e => {
        const sel = e.target.closest('select[data-autosubmit]');
        if (!sel) return;
        sel.form.querySelectorAll('[name="page"]').forEach(p => p.remove());
        sel.form.submit();
    });

    // ---------- Icon picker ----------
    const SUGGESTED_ICONS = ['bi-car-front', 'bi-car-front-fill', 'bi-truck', 'bi-truck-front', 'bi-bus-front',
        'bi-fuel-pump', 'bi-ev-station', 'bi-battery-charging', 'bi-speedometer', 'bi-speedometer2', 'bi-gear', 'bi-gear-wide', 'bi-tools', 'bi-wrench',
        'bi-shield-check', 'bi-shield-lock', 'bi-disc', 'bi-sign-turn-slight-right', 'bi-camera-video', 'bi-broadcast', 'bi-broadcast-pin', 'bi-snow', 'bi-thermometer-sun',
        'bi-window', 'bi-key', 'bi-power', 'bi-geo-alt', 'bi-map', 'bi-compass', 'bi-bluetooth', 'bi-wifi', 'bi-usb-plug', 'bi-android2', 'bi-apple', 'bi-music-note-beamed',
        'bi-brightness-high', 'bi-sun', 'bi-lightbulb', 'bi-link-45deg', 'bi-person-workspace', 'bi-people', 'bi-star', 'bi-award', 'bi-tag', 'bi-life-preserver',
        'bi-check2-circle', 'bi-lightning-charge', 'bi-droplet', 'bi-tree', 'bi-signpost', 'bi-stoplights', 'bi-cone-striped', 'bi-grid'];
    let allIconsPromise = null;
    function loadAllIcons() {
        // Full Bootstrap Icons list (name -> codepoint) from the same CDN as the icon font.
        allIconsPromise ??= fetch('https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.json')
            .then(r => r.ok ? r.json() : {})
            .then(map => Object.keys(map).map(n => 'bi-' + n))
            .catch(() => []);
        return allIconsPromise;
    }

    function initIconPickers(root = document) {
        root.querySelectorAll('[data-icon-picker]').forEach(picker => {
            if (picker.dataset.ready) return;
            picker.dataset.ready = '1';
            const hidden = picker.querySelector('[data-icon-value]');
            const toggle = picker.querySelector('[data-icon-toggle]');
            const panel = picker.querySelector('[data-icon-panel]');
            const search = picker.querySelector('[data-icon-search]');
            const grid = picker.querySelector('[data-icon-grid]');
            const count = picker.querySelector('[data-icon-count]');

            const sync = () => {
                const v = hidden.value;
                picker.querySelector('[data-icon-preview]').className = 'bi ' + (v || 'bi-question-lg');
                picker.querySelector('[data-icon-label]').textContent = v ? v.replace(/^bi-/, '').replace(/-/g, ' ') : 'Choose an icon…';
                grid.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.dataset.icon === v));
            };
            picker.sync = sync;
            hidden.addEventListener('change', sync);

            async function render() {
                const q = search.value.trim().toLowerCase().replace(/\s+/g, '-');
                let icons = SUGGESTED_ICONS;
                if (q) {
                    const all = await loadAllIcons();
                    icons = (all.length ? all : SUGGESTED_ICONS).filter(n => n.includes(q));
                }
                const shown = icons.slice(0, 240);
                grid.innerHTML = shown.map(n => `<button type="button" class="icon-option${n === hidden.value ? ' active' : ''}" data-icon="${n}" title="${n}" role="option"><i class="bi ${n}"></i></button>`).join('')
                    || '<div class="small text-muted-2 p-2">No icons match.</div>';
                count.textContent = q ? `${icons.length} match${icons.length === 1 ? '' : 'es'}${icons.length > shown.length ? ` (showing ${shown.length})` : ''}` : 'Suggested icons · search to see all';
            }
            toggle.addEventListener('click', () => {
                const open = panel.hidden;
                panel.hidden = !open;
                toggle.setAttribute('aria-expanded', open);
                if (open) { render(); setTimeout(() => search.focus(), 50); }
            });
            let t;
            search.addEventListener('input', () => { clearTimeout(t); t = setTimeout(render, 150); });
            search.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });
            grid.addEventListener('click', e => {
                const b = e.target.closest('[data-icon]');
                if (!b) return;
                hidden.value = b.dataset.icon;
                sync();
                panel.hidden = true;
                toggle.setAttribute('aria-expanded', 'false');
            });
            picker.querySelector('[data-icon-clear]').addEventListener('click', () => { hidden.value = ''; sync(); panel.hidden = true; });
            sync();
        });
    }

    // ---------- Add / edit modals (one form for both; edit buttons carry the row's values in data-edit) ----------
    function initModalForms() {
        document.querySelectorAll('[data-modal-form]').forEach(modalEl => {
            const form = modalEl.querySelector('form');
            const title = modalEl.querySelector('.modal-title');
            // Checkboxes have a hidden "false" twin with the same name: always address the visible control.
            const field = name => form.querySelector(`[name="${name}"]:not([type=hidden])`) || form.querySelector(`[name="${name}"]`);
            const defaults = {};
            form.querySelectorAll('input, select, textarea').forEach(el => {
                if (!el.name || el.name === '__RequestVerificationToken' || el.name === 'returnUrl' || el.type === 'file') return;
                if (el.type === 'hidden' && form.querySelector(`[name="${el.name}"][type=checkbox]`)) return;
                defaults[el.name] = el.type === 'checkbox' ? el.checked : el.value;
            });
            modalEl.addEventListener('show.bs.modal', e => {
                const trigger = e.relatedTarget;
                const data = trigger?.dataset.edit ? JSON.parse(trigger.dataset.edit) : null;
                form.querySelectorAll('.is-invalid').forEach(el => el.classList.remove('is-invalid'));
                Object.entries(defaults).forEach(([name, value]) => {
                    const el = field(name);
                    if (!el) return;
                    if (el.type === 'checkbox') el.checked = value; else el.value = value;
                });
                if (data) {
                    Object.entries(data).forEach(([key, value]) => {
                        const el = field(key);
                        if (!el || el.type === 'file') return;
                        if (el.type === 'checkbox') el.checked = !!value;
                        else el.value = value ?? '';
                    });
                }
                if (title) title.textContent = data ? (modalEl.dataset.editTitle || 'Edit') : (modalEl.dataset.addTitle || 'Add');
                modalEl.querySelectorAll('[data-icon-picker]').forEach(p => { p.querySelector('[data-icon-panel]').hidden = true; p.sync?.(); });
            });
            // Re-open with the errors after a failed save.
            if (modalEl.dataset.openOnLoad === 'true') bootstrap.Modal.getOrCreateInstance(modalEl).show();
        });
    }

    // ---------- Drag-and-drop ordering (features, reviews, car photos) ----------
    function initReorder() {
        if (!window.Sortable) return;
        document.querySelectorAll('[data-reorder-url][data-reorder-enabled="true"]').forEach(container => {
            Sortable.create(container, {
                handle: container.dataset.reorderHandle === 'none' ? undefined : '.drag-handle',
                draggable: '[data-id]',
                filter: container.dataset.reorderHandle === 'none' ? 'form, button, a' : undefined,
                preventOnFilter: false,
                animation: 160,
                ghostClass: 'sortable-ghost',
                onEnd: async evt => {
                    if (evt.oldIndex === evt.newIndex) return;
                    const ids = [...container.querySelectorAll(':scope > [data-id]')].map(el => parseInt(el.dataset.id, 10));
                    const res = await postJson(container.dataset.reorderUrl, { ids, offset: parseInt(container.dataset.offset || '0', 10) });
                    if (res.ok) {
                        toast(container.dataset.reorderSaved || 'Display order saved.', 'success', 2000);
                        container.dispatchEvent(new CustomEvent('reordered'));
                    } else {
                        toast('Could not save the new order. Reloading…', 'error');
                        setTimeout(() => location.reload(), 1200);
                    }
                }
            });
        });
    }

    // ---------- App-style phone UI ----------
    // Top-bar buttons show only their icon on phones, so give them an accessible name from their text.
    function initAppBar() {
        document.querySelectorAll('.topbar-actions .btn').forEach(btn => {
            const text = btn.textContent.trim();
            if (text && !btn.hasAttribute('aria-label')) btn.setAttribute('aria-label', text);
            if (text && !btn.title) btn.title = text;
            if (btn.querySelector('.bi-arrow-left')) btn.classList.add('appbar-back');
            else if (btn.classList.contains('btn-primary') && !document.querySelector('.app-fab')) {
                // Floating copy for phones (outside the blurred top bar so it can stick to the screen).
                btn.classList.add('appbar-primary');
                const fab = btn.cloneNode(true);
                fab.classList.remove('btn-sm', 'appbar-primary', 'btn', 'btn-primary');
                fab.classList.add('app-fab');
                document.body.appendChild(fab);
            }
        });
    }

    // Filter bars: on phones only the search box stays visible; the rest folds behind a "Filters" button.
    function initMobileFilters() {
        document.querySelectorAll('.a-card-header form.filters-bar').forEach(form => {
            const search = form.querySelector('input[type=search]');
            if (!search) return;
            const keep = search.closest('.input-group') || search;
            if (keep.parentElement !== form) return;
            keep.classList.add('m-keep');
            const ignored = ['sort', 'pageSize', 'search', 'page'];
            const fields = [...form.elements].filter(el => el.name && el.type !== 'hidden' && !ignored.includes(el.name) && el.type !== 'submit');
            const active = fields.filter(el => (el.type === 'checkbox' || el.type === 'radio') ? el.checked : el.value !== '').length
                + (form.querySelector('[name=sort]')?.value ? 1 : 0);
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'btn btn-light m-filter-toggle m-keep';
            btn.setAttribute('aria-expanded', 'false');
            btn.innerHTML = `<i class="bi bi-sliders"></i><span>${fields.length ? 'Filters' : 'Sort'}</span>${active ? `<b class="count">${active}</b>` : ''}`;
            keep.after(btn);
            const brk = document.createElement('span');
            brk.className = 'm-break';
            btn.after(brk);
            form.classList.add('m-filters');
            btn.addEventListener('click', () => {
                const open = form.classList.toggle('open');
                btn.setAttribute('aria-expanded', open);
            });
        });
    }

    // ---------- Responsive tables: on phones each row becomes a card; label cells from the column headers ----------
    function initResponsiveTables(root = document) {
        root.querySelectorAll('table.a-table').forEach(table => {
            table.classList.add('stack-sm');
            const heads = [...table.querySelectorAll('thead th')].map(th => th.textContent.trim());
            table.querySelectorAll('tbody tr:not(.empty-row)').forEach(tr => {
                let col = 0, main = null;
                [...tr.children].forEach(td => {
                    const head = heads[col] ?? '';
                    col += td.colSpan || 1;
                    if (td.querySelector('.drag-handle')) { td.classList.add('cell-handle'); return; }
                    if (td.classList.contains('cell-actions') || td.querySelector('.table-actions') || /^actions$/i.test(head) || (!head && td.querySelector('.btn'))) {
                        td.classList.add('cell-actions');
                        if (!td.textContent.trim() && !td.querySelector('a, button, form')) td.classList.add('cell-empty');
                        return;
                    }
                    if (td.classList.contains('cell-main')) { main = td; return; }
                    if (!main && head !== '#') { main = td; td.classList.add('cell-main'); return; }
                    if (!td.hasAttribute('data-label')) td.dataset.label = head;
                });
            });
        });
    }

    // ---------- Photo upload: preview, size check, drag to set the order, choose the main photo ----------
    function initPhotoStager() {
        const form = document.getElementById('uploadForm');
        const input = document.getElementById('photoFiles');
        const grid = document.getElementById('photoStage');
        const button = document.getElementById('uploadButton');
        const chosen = document.getElementById('photoChosen');
        if (!form || !input || !grid) return;
        let items = [];   // { file, url, w, h, tooBig, badType }
        let primary = 0;
        const canReorder = typeof DataTransfer !== 'undefined';

        function sync() {
            if (!canReorder) return;
            // Upload order = the order on screen, with the chosen main photo first among the new ones.
            const ordered = items.filter(i => !i.tooBig && !i.badType);
            const main = items[primary];
            if (main && ordered.includes(main)) { ordered.splice(ordered.indexOf(main), 1); ordered.unshift(main); }
            const dt = new DataTransfer();
            ordered.forEach(i => dt.items.add(i.file));
            input.files = dt.files;
        }
        function render() {
            if (primary >= items.length) primary = 0;
            grid.innerHTML = '';
            grid.hidden = items.length === 0;
            items.forEach((it, i) => {
                const bad = it.tooBig || it.badType;
                const tile = document.createElement('div');
                tile.className = 'img-tile staged' + (i === primary && !bad ? ' primary' : '') + (bad ? ' invalid' : '');
                tile.innerHTML = `
                    ${it.url ? `<img src="${it.url}" alt="">` : '<div class="d-flex h-100 align-items-center justify-content-center text-muted-2"><i class="bi bi-file-earmark-x fs-2"></i></div>'}
                    ${i === primary && !bad ? '<span class="img-badge"><i class="bi bi-star-fill me-1"></i>Main</span>' : ''}
                    <span class="img-order">${i + 1}</span>
                    <button type="button" class="btn btn-sm btn-light preview-remove" data-remove="${i}" aria-label="Remove ${escapeHtml(it.file.name)}"><i class="bi bi-x-lg"></i></button>
                    ${!bad && i !== primary ? `<button type="button" class="btn btn-sm btn-light set-main" data-main="${i}" title="Use as main photo"><i class="bi bi-star me-1"></i>Main</button>` : ''}
                    <div class="img-meta ${bad ? 'bad' : ''}">${formatBytes(it.file.size)}${it.w ? ` · ${it.w}×${it.h}` : ''}${it.tooBig ? ` · over ${MAX_MB} MB` : ''}${it.badType ? ' · use JPG, PNG or WebP' : ''}</div>`;
                grid.appendChild(tile);
            });
            const good = items.filter(i => !i.tooBig && !i.badType).length;
            if (button) button.disabled = good === 0;
            if (chosen) chosen.textContent = items.length === 0 ? '' : `${good} photo${good === 1 ? '' : 's'} ready${items.length > good ? ` · ${items.length - good} can't be used` : ''}${canReorder && good > 1 ? ' · drag to change the order' : ''}`;
            sync();
        }
        async function add(fileList) {
            for (const file of [...fileList]) {
                const badType = !ALLOWED.includes(file.type);
                const dims = badType ? { w: 0, h: 0, url: '' } : await imageDimensions(file);
                items.push({ file, url: dims.url, w: dims.w, h: dims.h, tooBig: file.size > MAX_BYTES, badType });
            }
            render();
        }
        input.addEventListener('change', () => {
            if (input.dataset.syncing) return;
            const files = [...input.files];
            if (!canReorder) { items = []; }
            add(files);
        });
        // Re-assigning input.files fires no change event, but guard anyway.
        grid.addEventListener('click', e => {
            const rm = e.target.closest('[data-remove]');
            const mk = e.target.closest('[data-main]');
            if (rm) {
                const idx = +rm.dataset.remove;
                const [gone] = items.splice(idx, 1);
                if (gone?.url) URL.revokeObjectURL(gone.url);
                if (idx < primary) primary--; else if (idx === primary) primary = 0;
                render();
            }
            if (mk) { primary = +mk.dataset.main; render(); }
        });
        if (window.Sortable && canReorder) {
            Sortable.create(grid, {
                animation: 180, filter: 'button', preventOnFilter: false, ghostClass: 'sortable-ghost',
                onEnd: evt => {
                    if (evt.oldIndex === evt.newIndex) return;
                    const main = items[primary];
                    const [moved] = items.splice(evt.oldIndex, 1);
                    items.splice(evt.newIndex, 0, moved);
                    primary = Math.max(0, items.indexOf(main));
                    render();
                }
            });
        }
        // Drop photos straight onto the drop zone.
        const zone = form.querySelector('.dropzone');
        if (zone) {
            ['dragenter', 'dragover'].forEach(ev => zone.addEventListener(ev, e => { e.preventDefault(); zone.classList.add('dragover'); }));
            ['dragleave', 'drop'].forEach(ev => zone.addEventListener(ev, e => { e.preventDefault(); zone.classList.remove('dragover'); }));
            zone.addEventListener('drop', e => add(e.dataTransfer.files));
        }
        form.addEventListener('submit', e => {
            sync();
            if (!input.files.length) { e.preventDefault(); toast('Choose at least one JPG, PNG or WebP photo.', 'error'); }
        });
    }

    // Existing photos: after dragging, the first one becomes the main photo; update the badges and numbers.
    function initPhotoGrid() {
        const grid = document.querySelector('[data-photo-grid]');
        if (!grid) return;
        grid.addEventListener('reordered', () => {
            grid.querySelectorAll(':scope > [data-id]').forEach((tile, i) => {
                tile.classList.toggle('primary', i === 0);
                tile.querySelector('.img-order')?.replaceChildren(String(i + 1));
                const badge = tile.querySelector('.img-badge');
                if (i === 0 && !badge) tile.insertAdjacentHTML('afterbegin', '<span class="img-badge"><i class="bi bi-star-fill me-1"></i>Main</span>');
                if (i !== 0 && badge) badge.remove();
            });
        });
    }

    // ---------- Dashboard charts ----------
    function initCharts() {
        const dataEl = document.getElementById('dashboard-data');
        if (!dataEl || !window.Chart) return;
        const d = JSON.parse(dataEl.textContent);
        const css = getComputedStyle(document.documentElement);
        const red = css.getPropertyValue('--sm-primary').trim() || '#d62839';
        const ink = '#0b1324', blue = '#2f6fe4', green = '#13a26b', amber = '#f2b134', purple = '#6f42c1', teal = '#148a8a', slate = '#8a93a3';
        Chart.defaults.font.family = 'Inter, system-ui, sans-serif';
        Chart.defaults.color = '#6b7486';
        Chart.defaults.plugins.legend.labels.usePointStyle = true;
        const grid = { color: 'rgba(11,19,36,.06)' };
        const money = v => new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP', maximumFractionDigits: 0 }).format(v);
        const el = id => document.getElementById(id);

        if (el('chartAdded')) new Chart(el('chartAdded'), {
            type: 'bar',
            data: { labels: d.addedMonthly.labels, datasets: [{ label: 'Cars added', data: d.addedMonthly.values, backgroundColor: ink, borderRadius: 6, maxBarThickness: 28 }] },
            options: { maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid }, x: { grid: { display: false } } } }
        });
        if (d.soldMonthly && el('chartSales')) new Chart(el('chartSales'), {
            data: {
                labels: d.soldMonthly.labels,
                datasets: [
                    { type: 'line', label: 'Sales value', data: d.revenueMonthly.values, borderColor: red, backgroundColor: 'rgba(214,40,57,.12)', fill: true, tension: .35, yAxisID: 'y1', pointRadius: 3 },
                    { type: 'bar', label: 'Cars sold', data: d.soldMonthly.values, backgroundColor: '#c8cfdb', borderRadius: 6, maxBarThickness: 26, yAxisID: 'y' }
                ]
            },
            options: {
                maintainAspectRatio: false, interaction: { mode: 'index', intersect: false },
                plugins: { tooltip: { callbacks: { label: c => c.dataset.yAxisID === 'y1' ? ` Sales value: ${money(c.raw)}` : ` Cars: ${c.raw}` } } },
                scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid, position: 'left' }, y1: { beginAtZero: true, position: 'right', grid: { display: false }, ticks: { callback: v => money(v) } }, x: { grid: { display: false } } }
            }
        });
        if (el('chartFuel')) new Chart(el('chartFuel'), {
            type: 'doughnut',
            data: { labels: d.byFuel.labels, datasets: [{ data: d.byFuel.values, backgroundColor: [ink, red, green, blue, amber, purple, teal, slate], borderWidth: 0 }] },
            options: { maintainAspectRatio: false, cutout: '68%', plugins: { legend: { position: 'bottom' } } }
        });
        if (el('chartBody')) new Chart(el('chartBody'), {
            type: 'bar',
            data: { labels: d.byBody.labels, datasets: [{ label: 'In stock', data: d.byBody.values, backgroundColor: [red, blue, green, amber, purple, teal, slate, ink], borderRadius: 6, maxBarThickness: 22 }] },
            options: { indexAxis: 'y', maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, ticks: { precision: 0 }, grid }, y: { grid: { display: false } } } }
        });
        if (el('chartEnquiries')) new Chart(el('chartEnquiries'), {
            type: 'polarArea',
            data: { labels: d.enquiryByStatus.labels, datasets: [{ data: d.enquiryByStatus.values, backgroundColor: ['rgba(47,111,228,.75)', 'rgba(20,138,138,.75)', 'rgba(242,177,52,.8)', 'rgba(111,66,193,.75)', 'rgba(19,162,107,.75)', 'rgba(138,147,163,.7)'], borderWidth: 0 }] },
            options: { maintainAspectRatio: false, plugins: { legend: { position: 'right' } }, scales: { r: { ticks: { precision: 0, backdropColor: 'transparent' }, grid } } }
        });
    }

    // ---------- Brand / Model / Variant dropdowns on the car form (with "type it in" for anything new) ----------
    async function initCatalogue() {
        const inputs = ['brand', 'model', 'variant'].map(k => document.querySelector(`[data-catalogue="${k}"]`));
        if (inputs.some(i => !i)) return;
        let brands;
        try { brands = await (await fetch('/admin/cars/catalogue')).json(); } catch { return; } // the text boxes still work
        const same = (a, b) => (a || '').toLowerCase() === (b || '').toLowerCase();
        const selects = inputs.map((input, i) => {
            const s = document.createElement('select');
            s.className = 'form-select';
            s.setAttribute('aria-label', ['Brand', 'Model', 'Variant'][i]);
            input.before(s);
            input.classList.add('mt-2');
            return s;
        });
        const listFor = i => {
            if (i === 0) return brands.map(b => b.name);
            const b = brands.find(x => same(x.name, inputs[0].value));
            if (i === 1) return (b?.models || []).map(m => m.name);
            return (b?.models || []).find(m => same(m.name, inputs[1].value))?.variants || [];
        };
        function sync(i, typing = false) {
            const list = listFor(i), value = inputs[i].value.trim();
            const known = list.find(n => same(n, value));
            const other = typing || (value && !known);
            selects[i].replaceChildren(new Option(['Choose a brand…', 'Choose a model…', 'Choose a variant…'][i], ''), ...list.map(n => new Option(n, n)), new Option('Other - type it in', '__other'));
            selects[i].value = other ? '__other' : (known || '');
            if (known && !typing) inputs[i].value = known;
            inputs[i].hidden = !other;
        }
        selects.forEach((s, i) => s.addEventListener('change', () => {
            const typing = s.value === '__other';
            inputs[i].value = typing ? '' : s.value;
            for (let j = i + 1; j < 3; j++) inputs[j].value = '';
            for (let j = i; j < 3; j++) sync(j, j === i && typing);
            if (typing) inputs[i].focus();
        }));
        inputs.forEach((input, i) => {
            input.addEventListener('catalogue-sync', () => [0, 1, 2].forEach(j => sync(j)));
            input.addEventListener('change', () => { for (let j = i + 1; j < 3; j++) sync(j); });
        });
        [0, 1, 2].forEach(j => sync(j));
    }

    function init() {
        initErrorSummary();
        initHoursEditor();
        initCatalogue();
        initIconPickers();
        initModalForms();
        initAppBar();
        initMobileFilters();
        initResponsiveTables();
        initReorder();
        initPhotoStager();
        initPhotoGrid();
        initCharts();
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
})();
