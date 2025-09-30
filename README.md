```sh
dotnet watch --project src/AppProxy.Web run --urls http://0.0.0.0:8080
```

## env variables

```yaml
# docker-compose.yml (u služby web)
environment:
  ASPNETCORE_URLS: http://0.0.0.0:8080
  ASPNETCORE_ENVIRONMENT: Development

  # Přepíše ReverseProxy:Clusters:upstream:Destinations:d1:Address
  ReverseProxy__Clusters__upstream__Destinations__d1__Address: "http://whoami/"

    ReverseProxy__Routes__app_route__Match__Path: "/app/{**remainder}"
    ReverseProxy__Routes__app_route__Transforms__0__PathRemovePrefix: "/app"
    ReverseProxy__Routes__app_route__Transforms__1__RequestHeaderOriginalHost: "true"
```

Dev Containers: Rebuild
Dev Containers: 