# Dockerfile genérico (multi-stage) usado por todos os serviços.
# Exemplo: docker build --build-arg PROJECT=src/Services/Catalog/Buynest.Catalog.Api/Buynest.Catalog.Api.csproj --build-arg ASSEMBLY=Buynest.Catalog.Api .

# Estágio 1 (build): imagem com o SDK completo, só para compilar/publicar
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /src
COPY . .
RUN dotnet publish "$PROJECT" -c Release -o /app/publish

# Estágio 2 (final): só o runtime do ASP.NET + os binários publicados (imagem bem menor)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG ASSEMBLY
ENV APP_ASSEMBLY=${ASSEMBLY}
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "dotnet ${APP_ASSEMBLY}.dll"]
