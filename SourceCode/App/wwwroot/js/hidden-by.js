// A field that is hidden while a list has a value (AppInputText with HiddenBy, 2026-12-05), such as a meeting's city and venue name,
// which are taken from the chosen venue. Markup:
//   <div data-hidden-by="Form.VenueLocalityId" hidden>...</div>
// The page renders the field hidden or not from the posted or stored values, and the service sets the hidden values when saved. A
// hidden field is still posted. This script only follows the list while editing; without JavaScript, the field keeps the state it
// was rendered with.
(function () {
    'use strict';

    function apply(element) {
        const form = element.closest('form');
        if (!form) return;
        const source = form.querySelector('select[name="' + CSS.escape(element.getAttribute('data-hidden-by')) + '"]');
        element.hidden = source !== null && source.value !== '';
    }

    function applyAll() {
        document.querySelectorAll('[data-hidden-by]').forEach(apply);
    }

    function changed(event) {
        const name = event.target && event.target.name;
        if (!name) return;
        document.querySelectorAll('[data-hidden-by]').forEach(function (element) {
            if (element.getAttribute('data-hidden-by') === name) apply(element);
        });
    }

    document.addEventListener('change', changed);
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', applyAll);
    else applyAll();
    if (window.Blazor && window.Blazor.addEventListener) window.Blazor.addEventListener('enhancedload', applyAll);
})();