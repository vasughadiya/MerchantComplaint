# Stage 1: Build the application
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /source

# Copy solution and project files
COPY ["backend/MerchantComplaint.sln", "backend/"]
COPY ["backend/src/MerchantComplaintAPI/*.csproj", "backend/src/MerchantComplaintAPI/"]
COPY ["backend/src/MerchantComplaint.Application/*.csproj", "backend/src/MerchantComplaint.Application/"]
COPY ["backend/src/MerchantComplaint.Domain/*.csproj", "backend/src/MerchantComplaint.Domain/"]
COPY ["backend/src/MerchantComplaint.Infrastructure/*.csproj", "backend/src/MerchantComplaint.Infrastructure/"]

# Restore
RUN dotnet restore "backend/MerchantComplaint.sln"

# Copy rest of the source code
COPY . .
WORKDIR "/source/backend/src/MerchantComplaintAPI"

# Publish
RUN dotnet publish "MerchantComplaintAPI.csproj" -c Release -o /app/publish

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MerchantComplaintAPI.dll"]


## Use the .NET 9.0 SDK image
#
#FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
#
#WORKDIR /src
#
#
#
## Copy solution and csproj files
#
#COPY ["backend/MerchantComplaint.sln", "./"]
#
#COPY ["backend/src/MerchantComplaintAPI/MerchantComplaintAPI.csproj", "src/MerchantComplaintAPI/"]
#
#COPY ["backend/src/MerchantComplaint.Application/MerchantComplaint.Application.csproj", "src/MerchantComplaint.Application/"]
#
#COPY ["backend/src/MerchantComplaint.Domain/MerchantComplaint.Domain.csproj", "src/MerchantComplaint.Domain/"]
#
#COPY ["backend/src/MerchantComplaint.Infrastructure/MerchantComplaint.Infrastructure.csproj", "src/MerchantComplaint.Infrastructure/"]
#
#
#
## Set NuGet packages path to Linux-compatible location
#
#ENV NUGET_PACKAGES=/root/.nuget/packages
#
#
#
## Restore dependencies
#
#RUN dotnet restore "MerchantComplaint.sln"
#
#
#
## Copy rest of the source
#
#COPY backend/ .
#
#
#
## Build and publish
#
#WORKDIR "/src/src/MerchantComplaintAPI"
#
#RUN dotnet restore "MerchantComplaintAPI.csproj" --no-cache --source "https://api.nuget.org/v3/index.json"
#
#RUN dotnet publish "MerchantComplaintAPI.csproj" -c Release -o /app/publish /p:RestoreFallbackFolders=
#
#
#
#
#
## Final runtime image
#
#FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
#
#WORKDIR /app
#
#COPY --from=build /app/publish .
#
#ENTRYPOINT ["dotnet", "MerchantComplaintAPI.dll"]