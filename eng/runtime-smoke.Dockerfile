FROM mcr.microsoft.com/dotnet/runtime:10.0-noble

RUN apt-get update \
    && apt-get install -y --no-install-recommends libdjvulibre21 \
    && rm -rf /var/lib/apt/lists/* \
    && test -z "$(dpkg-query -W -f='${db:Status-Status}' libdjvulibre-dev 2>/dev/null || true)" \
    && ldconfig -p | grep -q 'libdjvulibre\.so\.21 ' \
    && ! ldconfig -p | grep -q 'libdjvulibre\.so '

USER $APP_UID
ENTRYPOINT ["dotnet"]
