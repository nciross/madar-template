# Madar's preview session runner: the ASP.NET runtime, PostgreSQL, and the agent that starts an app's server package.
# Built from the madar-template folder: docker build -f runner/Dockerfile runner
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Madar.Runner.csproj --configuration Release --output /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
 && apt-get install --yes --no-install-recommends postgresql \
 && rm -rf /var/lib/apt/lists/*
COPY --from=build /out /runner
# The agent, PostgreSQL and the app all run as the image's unprivileged user.
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "/runner/Madar.Runner.dll"]
