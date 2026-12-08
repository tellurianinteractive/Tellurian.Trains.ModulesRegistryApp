// An element that is shown only while a list has one of some values (2026-12-08), such as the accommodation type, shown only for
// the category Accommodation. Markup:
//   <div data-shown-by="Form.Category" data-shown-values="3" hidden>...</div>
// The page renders the element hidden or not from the posted or stored values; a hidden field is still posted, and the service
// keeps only what belongs to the chosen value. This script only follows the list while editing; without JavaScript, the element
// keeps the state it was rendered with.
(function () {
    'use strict';

    function apply(element) {
        const form = element.closest('form');
        if (!form) return;
        const source = form.querySelector('select[name="' + CSS.escape(element.getAttribute('data-shown-by')) + '"]');
        if (source === null) return;
        const values = (element.getAttribute('data-shown-values') || '').split(',');
        element.hidden = !values.includes(source.value);
    }

    function applyAll() {
        document.querySelectorAll('[data-shown-by]').forEach(apply);
    }

    function changed(event) {
        const name = event.target && event.target.name;
        if (!name) return;
        document.querySelectorAll('[data-shown-by]').forEach(function (element) {
            if (element.getAttribute('data-shown-by') === name) apply(element);
        });
    }

    document.addEventListener('change', changed);
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', applyAll);
    else applyAll();
    if (window.Blazor && window.Blazor.addEventListener) window.Blazor.addEventListener('enhancedload', applyAll);
})();