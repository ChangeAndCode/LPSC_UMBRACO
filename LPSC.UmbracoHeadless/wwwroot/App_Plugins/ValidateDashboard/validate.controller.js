(function () {
    "use strict";

    function ValidateDashboardController($http) {
        var vm = this;
        vm.events = [];

        const apiBase = "https://firecrawl-events-backend.onrender.com";

        vm.loadEvents = function () {
            $http.get(`${apiBase}/api/custom-events/events/pending`)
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

        vm.loadEvents();
    }

    angular.module("umbraco").controller("ValidateDashboardController", ValidateDashboardController);
})();
