# DevOps Learning Project: Containerized Calculator

A simple C# console calculator with PostgreSQL persistence, built as a hands-on project to learn Docker, Docker Compose, and Kubernetes. Every calculation is saved to a database, and the app runs identically whether it's on bare metal, in Docker Compose, or inside a Kubernetes cluster.

This project is intentionally simple in its application logic — the point is the infrastructure and deployment pipeline around it, not the calculator itself.

## What this project demonstrates

- Connecting a .NET console app to PostgreSQL using Npgsql
- Writing a multi-stage Dockerfile to keep runtime images slim
- Running a multi-container app locally with Docker Compose
- Translating Compose services into Kubernetes objects (Deployment, Service, Secret, ConfigMap)
- Running a local Kubernetes cluster with minikube
- Debugging common container and pod issues (missing libraries, restart loops, image visibility)
- Interacting with running pods via `kubectl exec`

## Tech stack

- C# / .NET
- PostgreSQL 17
- Docker and Docker Compose
- Kubernetes (via minikube)


## Database schema

```sql
CREATE TABLE IF NOT EXISTS calculations (
    id SERIAL PRIMARY KEY,
    operand_a NUMERIC NOT NULL,
    operand_b NUMERIC NOT NULL,
    operator VARCHAR(1) NOT NULL,
    result NUMERIC NOT NULL,
    created_at TIMESTAMP DEFAULT NOW()
);
```

## Running locally with Docker Compose

Start the database and app together:

```bash
docker-compose down -v
docker-compose up --build
```

To interact with the calculator directly:

```bash
docker-compose run calculator
```

Type calculations in the form `5 + 3`, `10 * 4`, `7 / 2`. Type `exit` to quit.

## Running on Kubernetes (via minikube)

### 1. Start the cluster

```bash
minikube start --driver=docker
kubectl get nodes
```

### 2. Build the image inside minikube's Docker environment

```bash
eval $(minikube docker-env)
docker build -t test-calculator:local ./test
```

This must be re-run in any new terminal session, since `minikube docker-env` only affects the current shell.

### 3. Apply the Kubernetes manifests

```bash
kubectl apply -f postgres-secret.yaml
kubectl create configmap postgres-init-sql --from-file=init.sql
kubectl apply -f postgres.yaml
kubectl apply -f calculator.yaml
```

### 4. Check pod status

```bash
kubectl get pods
```

Both `postgres` and `calculator` pods should show status `Running`.

### 5. Run the calculator interactively

```bash
kubectl exec -it deployment/calculator -- dotnet test.dll
```

### 6. Check the database

```bash
kubectl exec -it deployment/postgres -- psql -U calcuser -d calculatordb
```

Then inside the psql shell:

```sql
SELECT * FROM calculations;
```

Or as a one-liner without an interactive shell:

```bash
kubectl exec deployment/postgres -- psql -U calcuser -d calculatordb -c "SELECT * FROM calculations;"
```

## Design notes and lessons learned

- **Connection string uses the service name, not `localhost`.** Both Docker Compose and Kubernetes provide internal DNS resolution by service name, so the app connects to `Host=postgres` rather than a hardcoded IP or `localhost`.
- **The calculator runs as `sleep infinity` in its Kubernetes Deployment.** Deployments expect long-running processes, but the calculator is interactive and waits for console input. Rather than exiting immediately (which caused a restart loop), the container idles and the app is launched on demand with `kubectl exec`.
- **Postgres config is delivered via a ConfigMap, not a bind mount.** Kubernetes pods can run on any node in a cluster, so a local file path from Docker Compose does not translate directly. The `init.sql` content is instead loaded into the cluster as a ConfigMap and mounted into the pod.
- **Credentials are stored in a Kubernetes Secret**, separate from the Postgres and calculator Deployment specs.

## Planned next steps

- Automate image build and deployment with Jenkins
- Replace `emptyDir` storage with a PersistentVolumeClaim so data survives pod restarts
- Add a container registry step instead of relying on minikube's local Docker environment
- Explore where managed cloud services (EKS/AKS/GKE, managed Postgres, cloud load balancers) would replace the local equivalents used here
