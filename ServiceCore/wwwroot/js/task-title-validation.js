(function () {
    'use strict';

    var duplicateMessage = 'Task name already exists. Please choose a different name.';

    function getProjectId(form) {
        var projectInput = form.querySelector('[name="ProjectId"]');
        if (!projectInput) return 0;
        return parseInt(projectInput.value, 10) || 0;
    }

    function getTaskId(form) {
        var idInput = form.querySelector('[name="Id"]');
        if (!idInput) return null;
        var id = parseInt(idInput.value, 10);
        return id > 0 ? id : null;
    }

    function getTitle(form) {
        var titleInput = form.querySelector('[name="Title"]');
        return titleInput ? titleInput.value.trim() : '';
    }

    function setTitleError(form, message) {
        var titleInput = form.querySelector('[name="Title"]');
        if (!titleInput) return;

        titleInput.classList.add('is-invalid');

        var errorSpan = form.querySelector('[data-valmsg-for="Title"]') ||
            titleInput.parentElement.querySelector('.text-danger');
        if (errorSpan) {
            errorSpan.textContent = message;
        }
    }

    function clearTitleError(form) {
        var titleInput = form.querySelector('[name="Title"]');
        if (!titleInput) return;

        titleInput.classList.remove('is-invalid');

        var errorSpan = form.querySelector('[data-valmsg-for="Title"]') ||
            titleInput.parentElement.querySelector('.text-danger');
        if (errorSpan) {
            errorSpan.textContent = '';
        }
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

    async function isTitleUnique(form) {
        var projectId = getProjectId(form);
        var title = getTitle(form);
        if (projectId <= 0 || !title) return true;

        var excludeId = getTaskId(form);
        var url = '/Tasks/CheckTitleUnique?projectId=' + encodeURIComponent(projectId) +
            '&title=' + encodeURIComponent(title) +
            (excludeId ? '&excludeId=' + encodeURIComponent(excludeId) : '');

        var response = await fetch(url, {
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        });

        if (!response.ok) return true;

        var data = await response.json();
        return data.isUnique === true;
    }

    document.addEventListener('DOMContentLoaded', function () {
        var form = document.querySelector('form[action*="/Tasks/Create"], form[action*="/Tasks/Edit"]');
        if (!form) return;

        form.addEventListener('submit', async function (event) {
            if (form.dataset.titleValidated === 'true') {
                form.dataset.titleValidated = 'false';
                return;
            }

            if (!isFormValid(form)) return;

            event.preventDefault();
            event.stopImmediatePropagation();

            clearTitleError(form);

            var unique = await isTitleUnique(form);
            if (!unique) {
                setTitleError(form, duplicateMessage);
                return;
            }

            form.dataset.titleValidated = 'true';

            if (window.scActionLoading) {
                var trigger = event.submitter || form.querySelector('[type="submit"]:not([disabled])');
                window.scActionLoading.disable(trigger);
                window.scActionLoading.show();
            }

            if (typeof form.requestSubmit === 'function') {
                form.requestSubmit(event.submitter || undefined);
            } else {
                form.submit();
            }
        }, true);
    });
})();
