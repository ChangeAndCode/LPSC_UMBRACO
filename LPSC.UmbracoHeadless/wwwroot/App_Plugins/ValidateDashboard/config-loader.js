angular.module("umbraco").run(function ($http, $rootScope) {
    $http.get("/config/config.json").then(function (res) {
        $rootScope.apiBase = res.data.apiBase;
    }).catch(function (err) {
        console.error("Error cargando configuración", err);
    });
});
