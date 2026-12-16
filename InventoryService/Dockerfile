FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore InventoryService/InventoryService.csproj
RUN dotnet publish InventoryService/InventoryService.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:5255
ENV ASPNETCORE_HTTP_PORTS=5255

ENTRYPOINT ["dotnet", "InventoryService.dll"]