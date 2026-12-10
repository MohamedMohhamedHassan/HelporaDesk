(function () {
    'use strict';

    var overlay = null;

    function getOverlay() {
        if (!overlay) {
            overlay = document.getElementById('sc-action-loading-overlay');
        }
        return overlay;
    }

    function showLoading() {
        var el = getOverlay();
        if (el) {
            el.classList.add('is-visible');
            el.setAttribute('aria-hidden', 'false');
        }
    }

    function disableTrigger(trigger) {
        if (!trigger || trigger.dataset.loadingDisabled === 'true') return;
        trigger.dataset.loadingDisabled = 'true';
        trigger.disabled = true;
        trigger.setAttribute('aria-busy', 'true');
    }

    function isFormValid(form) {
        if (typeof window.jQuery !== 'undefined') {
            var $form = window.jQuery(form);
            if ($form.length && typeof $form.valid === 'function' && $form.data('validator')) {
                return $form.valid();
            }
        }
        if (typeof form.checkValidity === 'function') {
            return form.checkValidity();
        }
        return true;
    }

    function shouldHandleForm(form) {
        if (!form || form.dataset.skipActionLoading === 'true') return false;
        if (form.dataset.taskTitleValidate === 'true') return false;
        var method = (form.getAttribute('method') || 'get').toLowerCase();
        return method === 'post';
    }

    function handleFormSubmit(event) {
        var form = event.target;
        if (!shouldHandleForm(form)) return;

        if (!isFormValid(form)) return;

        var trigger = event.submitter || form.querySelector('[type="submit"]:not([disabled])');
        disableTrigger(trigger);
        showLoading();
    }

    function handleStandaloneAction(event) {
        var trigger = event.currentTarget;
        if (trigger.disabled || trigger.dataset.loadingDisabled === 'true') return;
        if (trigger.dataset.skipActionLoading === 'true') return;

        disableTrigger(trigger);
        showLoading();
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('form').forEach(function (form) {
            form.addEventListener('submit', handleFormSubmit);
        });

        document.querySelectorAll(
            'button[type="submit"]:not(form button), ' +
            'input[type="submit"]:not(form input), ' +
            'button[data-action-loading="true"], ' +
            'a.btn[data-action-loading="true"]'
        ).forEach(function (el) {
            el.addEventListener('click', handleStandaloneAction);
        });
    });

    window.scActionLoading = {
        show: showLoading,
        disable: disableTrigger
    };
})();
