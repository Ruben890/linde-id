FROM mcr.microsoft.com/dotnet/sdk:10.0.403 AS backend
WORKDIR /workspace
COPY global.json ./
COPY backend ./backend
COPY contracts ./contracts
RUN dotnet restore backend/src/Host/Api/LindeId.Api.csproj --locked-mode
RUN dotnet publish backend/src/Host/Api/LindeId.Api.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime
WORKDIR /app
COPY --from=backend /publish ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "LindeId.Api.dll"]
