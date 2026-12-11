(function () {
    const messagesElement = document.getElementById("validation-messages");
    const messages = messagesElement ? JSON.parse(messagesElement.textContent) : {};

    function formatMessage(template, values) {
        return values.reduce((message, value, index) =>
            message.replaceAll(`{${index}}`, value), template);
    }

    function findField(form, otherAttribute) {
        const name = otherAttribute.replace("*.", "");
        return form.elements.namedItem(name);
    }

    function validateField(form, field) {
        field.setCustomValidity("");

        if (field.disabled) {
            return true;
        }

        const value = field.value;
        const isOptional = value === "";

        if (field.dataset.valRequired !== undefined && isOptional) {
            field.setCustomValidity(field.dataset.valRequired);
            return false;
        }

        if (field.dataset.valEmail !== undefined && !isOptional &&
            !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
            field.setCustomValidity(field.dataset.valEmail);
            return false;
        }

        if (field.dataset.valRegex !== undefined && !isOptional) {
            const pattern = field.dataset.valRegexPattern;
            if (pattern && !new RegExp(pattern).test(value)) {
                field.setCustomValidity(field.dataset.valRegex);
                return false;
            }
        }

        if (field.dataset.valLength !== undefined && !isOptional) {
            const minimum = Number(field.dataset.valLengthMin || 0);
            const maximum = Number(field.dataset.valLengthMax || 0);
            if (value.length < minimum || (maximum > 0 && value.length > maximum)) {
                field.setCustomValidity(formatMessage(field.dataset.valLength, [minimum, maximum]));
                return false;
            }
        }

        if (field.dataset.valMinlength !== undefined && !isOptional &&
            value.length < Number(field.dataset.valMinlengthMin)) {
            field.setCustomValidity(formatMessage(field.dataset.valMinlength, [field.dataset.valMinlengthMin]));
            return false;
        }

        if (field.dataset.valMaxlength !== undefined && !isOptional &&
            value.length > Number(field.dataset.valMaxlengthMax)) {
            field.setCustomValidity(formatMessage(field.dataset.valMaxlength, [field.dataset.valMaxlengthMax]));
            return false;
        }

        if (field.dataset.valEqualto !== undefined && !isOptional) {
            const otherField = findField(form, field.dataset.valEqualtoOther || "*." + field.name);
            if (otherField && value !== otherField.value) {
                field.setCustomValidity(field.dataset.valEqualto);
                return false;
            }
        }

        if (field.dataset.valRange !== undefined && !isOptional) {
            const number = Number(value);
            const minimum = Number(field.dataset.valRangeMin);
            const maximum = Number(field.dataset.valRangeMax);
            if (!Number.isNaN(number) && (number < minimum || number > maximum)) {
                field.setCustomValidity(formatMessage(field.dataset.valRange, [minimum, maximum]));
                return false;
            }
        }

        if (field.dataset.valNumber !== undefined && !isOptional && Number.isNaN(Number(value))) {
            field.setCustomValidity(messages.number);
            return false;
        }

        return true;
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("form").forEach(function (form) {
            form.addEventListener("submit", function (event) {
                let valid = true;

                form.querySelectorAll("input, select, textarea").forEach(function (field) {
                    if (!validateField(form, field)) {
                        valid = false;
                    }
                });

                if (!form.checkValidity()) {
                    valid = false;
                }

                if (!valid) {
                    event.preventDefault();
                    event.stopImmediatePropagation();
                    form.reportValidity();
                }
            });

            form.querySelectorAll("input, select, textarea").forEach(function (field) {
                field.addEventListener("input", function () {
                    validateField(form, field);
                });
                field.addEventListener("change", function () {
                    validateField(form, field);
                });
            });
        });
    });
})();
