# ---------- Estágio 1: build (SDK completo; só existe durante a construção) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só os .csproj primeiro: o restore fica em cache enquanto as dependências não mudarem
COPY src/MedAgenda.Domain/MedAgenda.Domain.csproj src/MedAgenda.Domain/
COPY src/MedAgenda.Infrastructure/MedAgenda.Infrastructure.csproj src/MedAgenda.Infrastructure/
COPY src/MedAgenda.Api/MedAgenda.Api.csproj src/MedAgenda.Api/
RUN dotnet restore src/MedAgenda.Api/MedAgenda.Api.csproj

COPY src/ src/
RUN dotnet publish src/MedAgenda.Api/MedAgenda.Api.csproj \
    --configuration Release --output /app/publish --no-restore /p:UseAppHost=false

# ---------- Estágio 2: runtime (imagem menor, sem SDK nem código-fonte) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Metadados de rastreabilidade (preenchidos pelo pipeline)
ARG VERSION=dev
ARG GIT_SHA=unknown
ENV APP_VERSION=$VERSION \
    GIT_SHA=$GIT_SHA \
    ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

# Segurança: não executar como root (o usuário "app" já existe na imagem)
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "MedAgenda.Api.dll"]