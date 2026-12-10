import { formatDate, formatDateTime } from '../utils/format'

// Solo se habilita la ordenación que admite cada endpoint de la API.
export const municipalityColumns = [
    { accessorKey: 'id', header: 'Id', enableSorting: false },
    { accessorKey: 'name', header: 'Nombre', enableSorting: true },
    { accessorKey: 'gasStationCount', header: 'Estaciones', enableSorting: false },
    { id: 'actions', header: 'Acciones', enableSorting: false },
]

export const userColumns = [
    { accessorKey: 'name', header: 'Nombre', enableSorting: false },
    { accessorKey: 'email', header: 'Correo', enableSorting: false },
    {
        accessorKey: 'createdAt',
        header: 'Alta',
        cell: (context) => formatDate(context.getValue()),
        enableSorting: false,
    },
    { accessorKey: 'role', header: 'Rol', enableSorting: false },
    { id: 'actions', header: 'Acciones', enableSorting: false },
]

export const logColumns = [
    {
        accessorKey: 'date',
        header: 'Fecha',
        cell: (context) => formatDateTime(context.getValue()),
        enableSorting: false,
    },
    { accessorKey: 'level', header: 'Nivel', enableSorting: false },
    { accessorKey: 'service', header: 'Servicio', enableSorting: false },
    { id: 'request', header: 'Petición', enableSorting: false },
    { accessorKey: 'message', header: 'Mensaje', enableSorting: false },
]
