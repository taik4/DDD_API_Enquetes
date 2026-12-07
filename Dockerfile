# ---------- Estágio 1: build + publish ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restaura dependências primeiro (aproveita cache de camadas)
COPY Enquete.sln ./
COPY ["02 - Serviços/Enquete.Servicos.Api/Enquete.Servicos.Api.csproj", "02 - Serviços/Enquete.Servicos.Api/"]
COPY ["03 - Aplicação/Enquete.Aplicacao/Enquete.Aplicacao.csproj", "03 - Aplicação/Enquete.Aplicacao/"]
COPY ["04 - Domínio/Enquete.Dominio/Enquete.Dominio.csproj", "04 - Domínio/Enquete.Dominio/"]
COPY ["05 - Infra/Enquete.Infra.Data/Enquete.Infra.Data.csproj", "05 - Infra/Enquete.Infra.Data/"]
COPY ["05 - Infra/Enquete.Infra.IoC/Enquete.Infra.IoC.csproj", "05 - Infra/Enquete.Infra.IoC/"]
RUN dotnet restore "02 - Serviços/Enquete.Servicos.Api/Enquete.Servicos.Api.csproj"

COPY . .
RUN dotnet publish "02 - Serviços/Enquete.Servicos.Api/Enquete.Servicos.Api.csproj" \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Estágio 2: runtime enxuto ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

ARG APP_VERSION=dev
ENV APP_VERSION=${APP_VERSION} \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

LABEL org.opencontainers.image.title="enquete-api" \
      org.opencontainers.image.description="API REST de Enquetes (DDD, .NET 8)" \
      org.opencontainers.image.source="https://github.com/AdlerMrF/DDD_API_Enquetes" \
      org.opencontainers.image.version="${APP_VERSION}"

COPY --from=build /app/publish .

# Segurança: roda como usuário não-root (já existente na imagem oficial)
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "Enquete.Servicos.Api.dll"]
