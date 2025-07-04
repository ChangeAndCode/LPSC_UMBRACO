(function () {
    "use strict";

    function ValidateDashboardController($http, $rootScope) {
        var vm = this;
        vm.events = [];

        vm.loadEvents = function () {
            if (!$rootScope.apiBase) return;

            $http.get(`${$rootScope.apiBase}/api/custom-events/`)
                .then(function (res) {
                    vm.events = res.data.events || [];
                })
                .catch(function (err) {
                    console.error("Error cargando eventos", err);
                });
        };

        vm.toggleStatus = function (event) {
            const newStatus = event.status === "active" ? "inactive" : "active";

            $http.put(`${$rootScope.apiBase}/api/custom-events/events/status/${event._id}`, {
                status: newStatus
            }).then(function () {
                vm.loadEvents();
            }).catch(function (err) {
                console.error("Error al cambiar estado", err);
            });
        };

        vm.deleteEvent = function (event) {
            if (confirm(`¿Estás seguro de eliminar el evento "${event.name}"?`)) {
                $http.delete(`${$rootScope.apiBase}/api/custom-events/events/${event._id}`)
                    .then(function () {
                        vm.loadEvents(); // reload after delete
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
