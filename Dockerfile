# Api .NET. Contexto: raiz do repositório (docker build -t umpassim-api .).
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app
COPY Directory.Build.props ./
COPY src/UmPassim.Domain/UmPassim.Domain.csproj src/UmPassim.Domain/
COPY src/UmPassim.Infra/UmPassim.Infra.csproj src/UmPassim.Infra/
COPY src/UmPassim.Api/UmPassim.Api.csproj src/UmPassim.Api/
RUN dotnet restore src/UmPassim.Api
COPY src src
RUN dotnet publish src/UmPassim.Api -c Release -o /publicado --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /publicado .
# Usuário sem privilégios que já vem na imagem; a Api só escreve no banco.
USER $APP_UID
EXPOSE 8080
CMD ["dotnet", "UmPassim.Api.dll"]
