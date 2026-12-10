// Tells the user that the Registry is still working when the next page takes more than 5 seconds (decided 2026-12-10), as it
// may when the database is slow to answer and its connection is retried (Data/Resilience/ConnectionRetryInterceptor.cs).
// App.razor renders the notice in the user's language:
//   <div id="slow-notice" class="slow-notice" role="status" hidden>...</div>
// The timer starts when a link to another page is followed or a form is submitted (both Blazor's enhanced navigation and
// full loads), and stops when the next page has come (enhancedload, or a new document). A link or form marked
// data-slow-notice="off" (a download that stays on the page) and links to another window are left alone. When the database
// doesn't answer at all, the server answers with its own page (StatusPages/unavailable.html), which replaces this one.
// The click is seen in the capture phase after leave-guard.js, so a link it stops (the user stays) starts no timer, while the
// link it follows again does. The submit is seen in the bubble phase, as in busy-form.js, so a form that the browser's
// validation stops starts none.
(function () {
    'use strict';
    const delayMilliseconds = 5000;
    let timer = null;

    function notice() { return document.getElementById('slow-notice'); }

    function start() {
        stop();
        timer = setTimeout(function () {
            const element = notice();
            if (element) element.hidden = false;
        }, delayMilliseconds);
    }

    function stop() {
        if (timer !== null) clearTimeout(timer);
        timer = null;
        const element = notice();
        if (element) element.hidden = true;
    }

    function isOff(element) {
        return element.closest('[data-slow-notice="off"]') !== null;
    }

    function isPageLink(event, link) {
        if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return false;
        if (link.hasAttribute('download') || (link.target && link.target !== '_self' && link.target !== '_top')) return false;
        const href = link.getAttribute('href') || '';
        if (href.startsWith('#') || href.startsWith('javascript:') || href.startsWith('mailto:') || href.startsWith('tel:')) return false;
        const url = new URL(link.href, document.baseURI);
        if (url.origin !== location.origin) return false;
        return !(url.pathname === location.pathname && url.search === location.search && url.hash !== '');
    }

    document.addEventListener('click', function (event) {
        const link = event.target instanceof Element ? event.target.closest('a[href]') : null;
        if (!link || isOff(link) || !isPageLink(event, link)) return;
        start();
    }, true);

    document.addEventListener('submit', function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || isOff(form)) return;
        const target = (event.submitter && event.submitter.getAttribute('formtarget')) || form.getAttribute('target') || '';
        if (target !== '' && target !== '_self') return;
        start();
    });

    window.addEventListener('pageshow', stop);
    if (window.Blazor && window.Blazor.addEventListener) window.Blazor.addEventListener('enhancedload', stop);
})();
