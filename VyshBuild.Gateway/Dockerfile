# сборка: sdk-образ собирает и публикует проект
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY VyshBuild.Gateway.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

# запуск: лёгкий runtime-образ только с результатом сборки, слушает порт 8080
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "VyshBuild.Gateway.dll"]
