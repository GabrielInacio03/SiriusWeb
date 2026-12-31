FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN for p in Management Messaging Worker; do dotnet publish "$p" -c Release -o /out/$p || exit 1; done
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /srv
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet"]
