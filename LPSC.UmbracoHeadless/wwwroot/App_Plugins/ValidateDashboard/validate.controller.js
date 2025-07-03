(function () {
    "use strict";

    function ValidateDashboardController($http) {
        var vm = this;
        vm.events = [];

        const apiBase = "http://localhost:5000";

        vm.loadEvents = function () {
            $http.get(`${apiBase}/api/custom-events/`)
                .then(function (res) {
                    vm.events = res.data.events || [];
                })
                .catch(function (err) {
                    console.error("Error cargando eventos", err);
                });
        };

        vm.toggleStatus = function (event) {
            const newStatus = event.status === "active" ? "inactive" : "active";

            $http.put(`${apiBase}/api/custom-events/events/status/${event._id}`, {
                status: newStatus
            }).then(function () {
                vm.loadEvents();
            }).catch(function (err) {
                console.error("Error al cambiar estado", err);
            });
        };

        vm.deleteEvent = function (event) {
            if (confirm(`¿Estás seguro de eliminar el evento "${event.name}"?`)) {
                $http.delete(`${apiBase}/api/custom-events/events/${event._id}`)
                    .then(function () {
                        vm.loadEvents(); // recargar después de borrar
                    })
                    .catch(function (err) {
                        console.error("Error al eliminar evento", err);
                    });
            }
        };

        vm.loadEvents();
    }

    angular.module("umbraco").controller("ValidateDashboardController", ValidateDashboardController);
})();
