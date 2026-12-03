/* Car Dealer Website - small front-end helpers for the public site and the admin area. */
(function () {
    'use strict';

    // Shadow under the sticky navbar once the page scrolls; show the "back to top" button.
    const nav = document.querySelector('.site-nav');
    const backToTop = document.querySelector('.back-to-top');
    const onScroll = () => {
        const scrolled = window.scrollY > 10;
        nav?.classList.toggle('scrolled', scrolled);
        document.body.classList.toggle('scrolled', scrolled);
        backToTop?.classList.toggle('show', window.scrollY > 600);
    };
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
    backToTop?.addEventListener('click', () => window.scrollTo({ top: 0, behavior: 'smooth' }));

    // Fade-in for lazy images, and swap broken images for the placeholder.
    document.querySelectorAll('img.img-lazy').forEach(img => {
        const done = () => img.classList.add('loaded');
        if (img.complete) done(); else img.addEventListener('load', done, { once: true });
        img.addEventListener('error', () => {
            if (img.dataset.fallback && img.src.indexOf(img.dataset.fallback) === -1) img.src = img.dataset.fallback;
            done();
        }, { once: true });
    });

    // Red asterisk on labels of required fields.
    document.querySelectorAll('input[required], select[required], textarea[required], input[data-val-required], textarea[data-val-required]').forEach(el => {
        if (el.type === 'hidden' || el.type === 'checkbox') return;
        const label = el.id ? document.querySelector(`label[for="${el.id}"]`) : null;
        label?.classList.add('required');
    });

    // "Please wait..." on submit buttons so forms aren't sent twice.
    document.addEventListener('submit', e => {
        const form = e.target;
        if (!(form instanceof HTMLFormElement) || e.defaultPrevented) return;
        if (window.jQuery && jQuery(form).data('validator') && !jQuery(form).valid()) return;
        const btn = e.submitter || form.querySelector('[type="submit"]');
        if (!btn || btn.dataset.noLoading) return;
        setTimeout(() => {
            btn.disabled = true;
            btn.dataset.originalHtml = btn.innerHTML;
            btn.innerHTML = '<span class="spinner-border me-2" role="status" aria-hidden="true"></span>' + (btn.dataset.loadingText || 'Please wait...');
        }, 0);
    });
    // Pages restored with the back button must not stay "loading".
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('button[data-original-html]').forEach(b => {
            b.disabled = false;
            b.innerHTML = b.dataset.originalHtml;
            delete b.dataset.originalHtml;
        });
    });

    // Car page gallery: thumbnails follow the main photo and switch it when clicked.
    const gallery = document.getElementById('carPhotos');
    if (gallery) {
        const thumbs = document.querySelectorAll('.gallery-thumbs [data-bs-slide-to]');
        const counter = document.querySelector('.gallery-count [data-current]');
        gallery.addEventListener('slid.bs.carousel', e => {
            thumbs.forEach((t, i) => t.classList.toggle('active', i === e.to));
            thumbs[e.to]?.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'smooth' });
            if (counter) counter.textContent = e.to + 1;
        });
    }

    // Admin: open/close the sidebar (bottom sheet on phones).
    document.querySelectorAll('[data-sidebar-toggle]').forEach(b =>
        b.addEventListener('click', () => document.body.classList.toggle('sidebar-open')));
    document.querySelectorAll('[data-sidebar-close]').forEach(b =>
        b.addEventListener('click', () => document.body.classList.remove('sidebar-open')));

    // Hide success messages after a few seconds.
    document.querySelectorAll('.alert-dismissible.alert-success[data-autohide]').forEach(a =>
        setTimeout(() => bootstrap.Alert.getOrCreateInstance(a).close(), 5000));

    // Small pop-up message in the corner.
    function toast(message, type = 'success', ms = 3000) {
        let stack = document.querySelector('.toast-stack');
        if (!stack) { stack = document.createElement('div'); stack.className = 'toast-stack'; document.body.appendChild(stack); }
        const el = document.createElement('div');
        el.className = 'sm-toast ' + type;
        el.setAttribute('role', type === 'error' ? 'alert' : 'status');
        const icon = type === 'error' ? 'bi-exclamation-octagon-fill text-danger' : type === 'info' ? 'bi-info-circle-fill text-primary' : 'bi-check-circle-fill text-success';
        el.innerHTML = `<i class="bi ${icon}"></i><div></div>`;
        el.querySelector('div').textContent = message;
        stack.appendChild(el);
        setTimeout(() => el.remove(), ms);
    }
    window.CarDealer = Object.assign(window.CarDealer || {}, { toast });
    // Messages shown after a redirect fade away by themselves.
    document.querySelectorAll('[data-flash]').forEach(el => setTimeout(() => el.remove(), 4500));

    // Share button: the phone's share sheet, or copy the link.
    document.addEventListener('click', async e => {
        const btn = e.target.closest('[data-share-url]');
        if (!btn) return;
        const url = btn.dataset.shareUrl, title = btn.dataset.shareTitle || document.title;
        if (navigator.share) { try { await navigator.share({ title, url }); } catch { } return; }
        try { await navigator.clipboard.writeText(url); toast('Link copied.', 'info', 2000); }
        catch { toast('Copy this link: ' + url, 'info', 12000); }
    });

    // Heart buttons: save a car to the customer's account (sign in first if needed).
    document.addEventListener('click', async e => {
        const btn = e.target.closest('.fav-btn[data-car-id]');
        if (!btn) return;
        e.preventDefault();
        e.stopPropagation();
        btn.disabled = true;
        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
            const res = await fetch(`/saved/${btn.dataset.carId}/toggle`, { method: 'POST', headers: { 'RequestVerificationToken': token } });
            if (res.status === 401) {
                const data = await res.json().catch(() => ({}));
                toast('Sign in or create a free account to save cars.', 'info');
                setTimeout(() => { window.location.href = data.login || '/Identity/Account/Login'; }, 900);
                return;
            }
            if (res.status === 403) {
                const data = await res.json().catch(() => ({}));
                toast(data.message || 'This login can\'t save cars.', 'info', 4000);
                return;
            }
            if (!res.ok) throw new Error();
            const data = await res.json();
            document.querySelectorAll(`.fav-btn[data-car-id="${btn.dataset.carId}"]`).forEach(b => {
                b.classList.toggle('active', data.saved);
                b.setAttribute('aria-pressed', data.saved);
                const label = b.querySelector('.fav-label');
                if (label) label.textContent = data.saved ? 'Saved' : 'Save';
            });
            document.querySelectorAll('[data-saved-count]').forEach(c => { c.textContent = data.count; c.hidden = !data.count; });
            toast(data.saved ? 'Saved to your account.' : 'Removed from your saved cars.', 'success', 2200);
        } catch {
            toast('Could not update your saved cars. Please try again.', 'error');
        } finally {
            btn.disabled = false;
        }
    });

    // Cars page: filters apply as soon as they change, without reloading the whole page.
    // The server still renders everything, so it works the same without JavaScript.
    let filterRequest = 0;
    async function loadCars(url, push = true) {
        const results = document.getElementById('results');
        const current = ++filterRequest;
        results.style.opacity = '.5';
        try {
            const res = await fetch(url);
            if (!res.ok) throw new Error();
            const page = new DOMParser().parseFromString(await res.text(), 'text/html');
            if (current !== filterRequest) return; // a newer change is on its way
            const focused = document.activeElement?.closest('#filterForm') ? document.activeElement.name : null;
            document.getElementById('filterForm').replaceWith(page.getElementById('filterForm'));
            results.replaceChildren(...page.getElementById('results').childNodes);
            results.querySelectorAll('img.img-lazy').forEach(i => i.classList.add('loaded'));
            if (focused) document.getElementById('filterForm').elements[focused]?.focus();
            if (push) history.pushState({ cars: true }, '', url);
        } catch { window.location.href = url; }
        finally { results.style.opacity = ''; }
    }
    if (document.querySelector('[data-live-filters]')) {
        const addressOf = form => {
            const data = new URLSearchParams([...new FormData(form)].filter(([, v]) => v !== ''));
            return form.action.split('?')[0] + (data.size ? '?' + data : '');
        };
        document.addEventListener('change', e => {
            const form = e.target.closest('[data-live-filters]');
            if (form) {
                (e.target.dataset.clears || '').split(',').filter(Boolean).forEach(n => { if (form.elements[n]) form.elements[n].value = ''; });
                loadCars(addressOf(form));
            }
            if (e.target.matches('[data-live-sort]')) loadCars(addressOf(e.target.form));
        });
        document.addEventListener('submit', e => {
            if (!e.target.matches('[data-live-filters]')) return;
            e.preventDefault();
            loadCars(addressOf(e.target));
            const panel = document.getElementById('filters');
            if (panel?.classList.contains('show')) bootstrap.Offcanvas.getOrCreateInstance(panel).hide();
        });
        document.addEventListener('click', e => {
            const link = e.target.closest('[data-live-link]');
            if (!link || e.ctrlKey || e.metaKey) return;
            e.preventDefault();
            loadCars(link.href);
            if (link.classList.contains('page-link')) window.scrollTo({ top: 0, behavior: 'smooth' });
        });
        window.addEventListener('popstate', () => loadCars(location.href, false));
    }

    // Home page search: the models in stock for the chosen brand.
    document.querySelector('[data-home-brand]')?.addEventListener('change', async e => {
        const model = document.querySelector('[data-home-model]');
        model.replaceChildren(new Option('Any model', ''));
        model.disabled = true;
        if (!e.target.value) return;
        try {
            const list = await (await fetch('/cars/models?make=' + encodeURIComponent(e.target.value))).json();
            model.append(...list.map(m => new Option(m, m)));
            model.disabled = false;
        } catch { }
    });
})();
