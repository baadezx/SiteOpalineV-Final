// Opaline — comportamentos de interface.
(function () {
    'use strict';

    // Envia o formulário quando o campo muda (filtros do catálogo, quantidade na sacola).
    document.querySelectorAll('[data-autosubmit]').forEach(function (el) {
        el.addEventListener('change', function () { if (el.form) el.form.submit(); });
    });

    // Seletor de quantidade (− e +).
    document.querySelectorAll('[data-qty]').forEach(function (wrap) {
        var input = wrap.querySelector('input[type="number"]');
        if (!input) return;
        function clamp(v) {
            var min = parseInt(input.min || '1', 10), max = parseInt(input.max || '99', 10);
            if (isNaN(v)) v = min;
            return Math.min(Math.max(v, min), max);
        }
        wrap.querySelectorAll('[data-qty-step]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var step = parseInt(btn.getAttribute('data-qty-step'), 10);
                var novo = clamp(parseInt(input.value, 10) + step);
                if (novo === parseInt(input.value, 10)) return;
                input.value = novo;
                if (input.hasAttribute('data-autosubmit') && input.form) input.form.submit();
            });
        });
        input.addEventListener('blur', function () { input.value = clamp(parseInt(input.value, 10)); });
    });

    // Evita envio duplicado em formulários sensíveis.
    document.querySelectorAll('form[data-once]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (form.dataset.sending === '1') { e.preventDefault(); return; }
            setTimeout(function () {
                if (e.defaultPrevented) return;
                form.dataset.sending = '1';
                form.querySelectorAll('button[type="submit"]').forEach(function (b) {
                    b.classList.add('is-busy');
                    b.setAttribute('aria-busy', 'true');
                });
            }, 0);
        });
    });

    // Checkout: atualiza frete/prazo/total no resumo ao escolher a entrega (o servidor recalcula e valida ao confirmar).
    document.querySelectorAll('form[data-checkout]').forEach(function (form) {
        var subtotal = parseFloat(form.getAttribute('data-subtotal') || '0');
        var fmt = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
        function atualizar() {
            var sel = form.querySelector('input[name="freteCodigo"]:checked');
            if (!sel) return;
            var valor = parseFloat(sel.getAttribute('data-valor') || '0');
            var f = form.querySelector('[data-resumo-frete]'), p = form.querySelector('[data-resumo-prazo]'), t = form.querySelector('[data-resumo-total]');
            if (f) f.textContent = valor === 0 ? 'Grátis' : fmt.format(valor);
            if (p) p.textContent = 'até ' + sel.getAttribute('data-prazo') + ' dia(s)';
            if (t) t.textContent = fmt.format(subtotal + valor);
        }
        form.querySelectorAll('input[name="freteCodigo"]').forEach(function (r) { r.addEventListener('change', atualizar); });
        form.querySelectorAll('input[name="enderecoId"]').forEach(function (r) {
            r.addEventListener('change', function () {
                form.querySelectorAll('.op-addr').forEach(function (l) { l.classList.remove('op-addr--sel'); });
                if (r.closest('.op-addr')) r.closest('.op-addr').classList.add('op-addr--sel');
            });
        });
    });
})();
