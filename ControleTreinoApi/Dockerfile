# Etapa 1: compila e publica a API usando o SDK do .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só o .csproj primeiro para aproveitar o cache do restore
COPY ControleTreinoApi.csproj .
RUN dotnet restore

# Copia o restante do código e publica
COPY . .
RUN dotnet publish ControleTreinoApi.csproj -c Release -o /app --no-restore

# Etapa 2: imagem final, só com o runtime (menor e mais leve)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Porta em que a API escuta dentro do container
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ControleTreinoApi.dll"]