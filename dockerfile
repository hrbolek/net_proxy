# build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ./src ./src
RUN dotnet restore src/AppProxy.Web/AppProxy.Web.csproj \
 && dotnet add src/AppProxy.Web package Yarp.ReverseProxy \
 && dotnet publish src/AppProxy.Web -c Release -o /app

# run
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AppProxy.Web.dll"]
