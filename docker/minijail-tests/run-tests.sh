docker create --name minijail-test-container minijail-test
docker start minijail-test-container
docker wait minijail-test-container
docker logs minijail-test-container
docker rm minijail-test-container
