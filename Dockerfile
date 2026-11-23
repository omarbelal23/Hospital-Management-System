FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Hospital.API/Hospital.API.csproj Hospital.API/
COPY Hospital.Application/Hospital.Application.csproj Hospital.Application/
COPY Hospital.Domain/Hospital.Domain.csproj Hospital.Domain/
COPY Hospital.Infrastructure/Hospital.Infrastructure.csproj Hospital.Infrastructure/
RUN dotnet restore Hospital.API/Hospital.API.csproj

COPY Hospital.API/ Hospital.API/
COPY Hospital.Application/ Hospital.Application/
COPY Hospital.Domain/ Hospital.Domain/
COPY Hospital.Infrastructure/ Hospital.Infrastructure/
RUN dotnet publish Hospital.API/Hospital.API.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER $APP_UID
CMD ["sh", "-c", "exec dotnet Hospital.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
