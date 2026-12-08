<template>
    <footer class="site-footer">
        <RouterLink class="site-brand" to="/">
            <img src="/images/Logo_comprimido.png" alt="" />
            <span>Gasolineras de Asturias</span>
        </RouterLink>
        <p>MIW · Servicios Web · {{ new Date().getFullYear() }} · Datos del Ministerio para la Transición Ecológica</p>
        <nav aria-label="Pie de página">
            <RouterLink to="/estaciones-de-servicio">Estaciones de servicio</RouterLink>
        </nav>
    </footer>
</template>
