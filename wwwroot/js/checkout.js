(function () {
    var methods = {
        UPI: 'UPI',
        CreditDebit: 'CreditDebit',
        COD: 'COD'
    };

    var submitLabels = {};
    submitLabels[methods.UPI] = 'Verify UPI Payment & Place Order';
    submitLabels[methods.CreditDebit] = 'Pay & Place Order';
    submitLabels[methods.COD] = 'Place Order';

    function getSelectedMethod() {
        var selected = document.querySelector('input[name="PaymentMethod"]:checked');
        return selected ? selected.value : methods.COD;
    }

    function togglePaymentPanels() {
        var method = getSelectedMethod();
        var panels = document.querySelectorAll('.payment-panel');
        panels.forEach(function (panel) {
            var isActive = panel.getAttribute('data-method') === method;
            panel.classList.toggle('active', isActive);
        });

        var submitText = document.getElementById('checkoutSubmitText');
        if (submitText) {
            submitText.textContent = submitLabels[method] || 'Place Order';
        }
    }

    function formatCardNumber(value) {
        var digits = value.replace(/\D/g, '').slice(0, 16);
        return digits.replace(/(\d{4})(?=\d)/g, '$1 ').trim();
    }

    function formatExpiry(value) {
        var digits = value.replace(/\D/g, '').slice(0, 4);
        if (digits.length >= 3) {
            return digits.slice(0, 2) + '/' + digits.slice(2);
        }
        return digits;
    }

    function bindPaymentInputs() {
        var cardNumber = document.getElementById('CardNumber');
        if (cardNumber) {
            cardNumber.addEventListener('input', function () {
                cardNumber.value = formatCardNumber(cardNumber.value);
            });
        }

        var cardExpiry = document.getElementById('CardExpiry');
        if (cardExpiry) {
            cardExpiry.addEventListener('input', function () {
                cardExpiry.value = formatExpiry(cardExpiry.value);
            });
        }

        var cardCvv = document.getElementById('CardCvv');
        if (cardCvv) {
            cardCvv.addEventListener('input', function () {
                cardCvv.value = cardCvv.value.replace(/\D/g, '').slice(0, 4);
            });
        }

        var upiTxn = document.getElementById('UpiTransactionId');
        if (upiTxn) {
            upiTxn.addEventListener('input', function () {
                upiTxn.value = upiTxn.value.replace(/[^a-zA-Z0-9]/g, '').slice(0, 22);
            });
        }
    }

    function bindFormSubmit() {
        var form = document.getElementById('checkoutForm');
        var submitBtn = document.getElementById('checkoutSubmitBtn');
        if (!form || !submitBtn) {
            return;
        }

        form.addEventListener('submit', function () {
            submitBtn.disabled = true;
            submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin mr-2"></i> Processing...';
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('input[name="PaymentMethod"]').forEach(function (radio) {
            radio.addEventListener('change', togglePaymentPanels);
        });

        bindPaymentInputs();
        bindFormSubmit();
        togglePaymentPanels();
    });
})();
