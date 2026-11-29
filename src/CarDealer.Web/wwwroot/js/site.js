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
})();
