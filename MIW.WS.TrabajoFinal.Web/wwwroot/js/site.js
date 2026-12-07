// Comportamientos mínimos de la interfaz (sin frameworks).
document.addEventListener('DOMContentLoaded', () => {
    // Panel de filtros en móvil (mismas clases que Carburo: .abierto / .visible)
    const panel = document.getElementById('asideFiltros');
    const overlay = document.querySelector('.filter-overlay');
    const setFiltros = (abierto) => {
        panel?.classList.toggle('abierto', abierto);
        overlay?.classList.toggle('visible', abierto);
        document.querySelectorAll('[data-filters-toggle]').forEach(b => b.setAttribute('aria-expanded', String(abierto)));
    };
    document.querySelectorAll('[data-filters-toggle]').forEach(b =>
        b.addEventListener('click', () => setFiltros(!panel?.classList.contains('abierto'))));
    document.querySelectorAll('[data-filters-close]').forEach(b => b.addEventListener('click', () => setFiltros(false)));
    overlay?.addEventListener('click', () => setFiltros(false));

    // Cambios en los desplegables de filtros/orden: aplicar directamente
    document.querySelectorAll('[data-autosubmit]').forEach(el =>
        el.addEventListener('change', () => el.form?.requestSubmit()));

    // Campos decimales: se acepta coma o punto (el servidor espera punto)
    document.querySelectorAll('form').forEach(form =>
        form.addEventListener('submit', () =>
            form.querySelectorAll('input[inputmode="decimal"]').forEach(i => i.value = i.value.replace(',', '.'))));

    // Confirmación antes de acciones destructivas
    document.querySelectorAll('form[data-confirm]').forEach(form =>
        form.addEventListener('submit', (e) => {
            if (!confirm(form.dataset.confirm)) e.preventDefault();
        }));
});
