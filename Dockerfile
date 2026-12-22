# Imagen de Aportes.
# El contexto lo arma Publicar.ps1 (staging):
#   Aportes/Directory.Build.props
#   Aportes/src/...
#   DeudaFiliales.Login/Sistemas.Data
#   DeudaFiliales.Login/Sistemas.UI.Shared
#
# No hacer "docker build ." desde este repo: faltan Sistemas.Data / UI.Shared.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /build

COPY Aportes/Directory.Build.props Aportes/
COPY Aportes/src/Aportes.Web/Aportes.Web.csproj Aportes/src/Aportes.Web/
COPY Aportes/src/Aportes.Aplicacion/Aportes.Aplicacion.csproj Aportes/src/Aportes.Aplicacion/
COPY Aportes/src/Aportes.Datos/Aportes.Datos.csproj Aportes/src/Aportes.Datos/
COPY Aportes/src/Aportes.Dominio/Aportes.Dominio.csproj Aportes/src/Aportes.Dominio/
COPY DeudaFiliales.Login/Sistemas.Data/Sistemas.Data.csproj DeudaFiliales.Login/Sistemas.Data/
COPY DeudaFiliales.Login/Sistemas.UI.Shared/Sistemas.UI.Shared.csproj DeudaFiliales.Login/Sistemas.UI.Shared/

WORKDIR /build/Aportes/src/Aportes.Web
RUN dotnet restore Aportes.Web.csproj

COPY Aportes/src/Aportes.Web/ /build/Aportes/src/Aportes.Web/
COPY Aportes/src/Aportes.Aplicacion/ /build/Aportes/src/Aportes.Aplicacion/
COPY Aportes/src/Aportes.Datos/ /build/Aportes/src/Aportes.Datos/
COPY Aportes/src/Aportes.Dominio/ /build/Aportes/src/Aportes.Dominio/
COPY DeudaFiliales.Login/Sistemas.Data/ /build/DeudaFiliales.Login/Sistemas.Data/
COPY DeudaFiliales.Login/Sistemas.UI.Shared/ /build/DeudaFiliales.Login/Sistemas.UI.Shared/

RUN dotnet publish Aportes.Web.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
WORKDIR /app
COPY --from=build /app/publish .

RUN apt-get update && apt-get install -y curl && \
    curl -sSL -O https://packages.microsoft.com/config/ubuntu/$(grep VERSION_ID /etc/os-release | cut -d '"' -f 2)/packages-microsoft-prod.deb && \
    dpkg -i packages-microsoft-prod.deb && rm packages-microsoft-prod.deb && \
    apt-get update && \
    ACCEPT_EULA=Y DEBIAN_FRONTEND=noninteractive apt-get install -y msodbcsql18 unixodbc unixodbc-dev libgssapi-krb5-2 curl tzdata fonts-dejavu-core && \
    apt-get clean && rm -rf /var/lib/apt/lists/*

# SQL Server 2008 R2: OpenSSL 3 exige TLS 1.0 / SECLEVEL=0
RUN printf 'openssl_conf = default_conf\n\n[default_conf]\nssl_conf = ssl_sect\n\n[ssl_sect]\nsystem_default = system_default_sect\n\n[system_default_sect]\nMinProtocol = TLSv1.0\nCipherString = DEFAULT:@SECLEVEL=0\n' > /etc/ssl/openssl-compat.cnf
ENV OPENSSL_CONF=/etc/ssl/openssl-compat.cnf
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV TZ=America/Argentina/Buenos_Aires

EXPOSE 8080
ENTRYPOINT ["dotnet", "Aportes.Web.dll"]
