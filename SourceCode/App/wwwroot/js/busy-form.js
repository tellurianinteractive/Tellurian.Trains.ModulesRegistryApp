// Shows that a posted form is on its way on a static SSR page (Migration step 3.6), since a save can take a few seconds:
//   <form method="post"> ... </form>  and, for a slow one with a message,  <form method="post" data-busy="id-of-message">
//   with  <div id="id-of-message" hidden>...</div>
// On submit the form is marked busy, the icon of the button that submitted it becomes a spinner, the message (if any) is shown,
// and a second submit of the form is ignored. The page that comes back is rendered by the server without these marks, so nothing
// needs to be reset, except when the browser shows the page again from its cache (back button). Without JavaScript the form posts
// as usual. GET forms (filters) and forms posted to another window are left alone.
// The second submit is stopped in the capture phase, before Blazor's enhanced form handling. The form is marked busy in the bubble
// phase, so a form that Blazor's validation stops in the capture phase (invalid input) is never marked.
(function () {
    'use strict';
    const spinner = 'fa fa-spinner fa-spin';

    function isPosted(form, submitter) {
        const method = (submitter && submitter.getAttribute('formmethod')) || form.getAttribute('method') || '';
        const target = (submitter && submitter.getAttribute('formtarget')) || form.getAttribute('target') || '';
        return method.toLowerCase() === 'post' && (target === '' || target === '_self');
    }

    document.addEventListener('submit', function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.classList.contains('form-busy')) return;
        event.preventDefault();
        event.stopImmediatePropagation();
    }, true);

    document.addEventListener('submit', function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !isPosted(form, event.submitter)) return;
        form.classList.add('form-busy');
        form.setAttribute('aria-busy', 'true');
        const icon = event.submitter && event.submitter.querySelector('.fa');
        if (icon) {
            icon.setAttribute('data-busy-icon', icon.className);
            icon.className = spinner;
        }
        const message = form.dataset.busy && document.getElementById(form.dataset.busy);
        if (message) message.hidden = false;
    });

    // A page shown again from the browser's cache still has the marks of the post it left with.
    window.addEventListener('pageshow', function (event) {
        if (!event.persisted) return;
        document.querySelectorAll('form.form-busy').forEach(function (form) {
            form.classList.remove('form-busy');
            form.removeAttribute('aria-busy');
            const message = form.dataset.busy && document.getElementById(form.dataset.busy);
            if (message) message.hidden = true;
        });
        document.querySelectorAll('[data-busy-icon]').forEach(function (icon) {
            icon.className = icon.getAttribute('data-busy-icon');
            icon.removeAttribute('data-busy-icon');
        });
    });
})();