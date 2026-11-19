(function (jquery) {
    const messagesElement = document.getElementById("validation-messages");
    const messages = JSON.parse(messagesElement.textContent);
    jquery.extend(jquery.validator.messages, messages);
})(window.jQuery);
