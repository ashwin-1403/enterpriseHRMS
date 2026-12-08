# ---- Build ------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first so the package layer is cached between code changes.
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Hrms.Domain/Hrms.Domain.csproj src/Hrms.Domain/
COPY src/Hrms.Application/Hrms.Application.csproj src/Hrms.Application/
COPY src/Hrms.Infrastructure/Hrms.Infrastructure.csproj src/Hrms.Infrastructure/
COPY src/Hrms.Web/Hrms.Web.csproj src/Hrms.Web/
RUN dotnet restore src/Hrms.Web/Hrms.Web.csproj

COPY src/ src/
RUN dotnet publish src/Hrms.Web/Hrms.Web.csproj -c Release -o /app --no-restore

# ---- Runtime ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080 \
    Serilog__WriteTo__1__Args__path=/tmp/logs/hrms-.log
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "Hrms.Web.dll"]
