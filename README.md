# SCM-4267 – Microservices and API Integration



## 1. Project Overview



This project implements a Retail Microservices System using ASP.NET Core and .NET 10.



The system consists of two main services that communicate using different integration technologies.



## 2. System Architecture



### Service A: OrderService

OrderService manages customer orders and provides:



- REST API for order management.

- SOAP 1.1 endpoint for availability queries.

- WebSocket endpoint for real-time order notifications.

- JWT authentication and role-based authorization.

- gRPC client integration with InventoryService.



### Service B: InventoryService

InventoryService manages resource availability and provides:



- gRPC service.

- Resource availability queries.

- Reservation operations.

- Capacity adjustment.

- Reservation release.



## 3. Resources and Business Rules



The system uses the following initial resources:



| Resource ID | Initial Capacity |

|---|---:|

| 4267-R1 | 4287 |

| 4267-R2 | 4292 |

| 4267-R3 | 4297 |



Business rule:



Resource `4267-R1` must always retain at least 2 units after a reservation or adjustment.



The system rejects invalid quantities, insufficient capacity, and duplicate transaction IDs.



## 4. Technologies Used



- C#

- .NET 10

- ASP.NET Core Web API

- REST

- gRPC

- Protocol Buffers

- SOAP 1.1

- WebSockets

- JWT Authentication

- Docker

- Docker Compose

- Kubernetes

- PowerShell

- Git and GitHub



## 5. Main Endpoints



OrderService:



| Purpose | Endpoint |

|---|---|

| Login | POST `/api/auth/login` |

| Get all orders | GET `/api/orders` |

| Get order by ID | GET `/api/orders/{id}` |

| Create order | POST `/api/orders` |

| Update order | PUT `/api/orders/{id}` |

| Cancel order | DELETE `/api/orders/{id}` |

| SOAP endpoint | `/OrderService.asmx` |

| SOAP WSDL | `/OrderService.asmx?wsdl` |

| WebSocket | `/ws/orders` |



The REST endpoints require JWT authentication. Updating and deleting orders require the Admin role.



The OpenAPI document is available in Development mode at:



`/openapi/v1.json`



## 6. Authentication



The project uses JWT authentication.



Demo login accounts:



| Username | Password | Role |

|---|---|---|

| admin | Admin123 | Admin |

| user | User123 | User |



These credentials are for demonstration and testing only.



The JWT signing secret is supplied through the `JWT_SECRET` environment variable. It must not be committed to Git.



## 7. Docker



Build the InventoryService image:



`docker build -t inventory-service:1.1 -f InventoryService/Dockerfile .`



Build the OrderService image:



`docker build -t order-service:1.1 -f OrderService/Dockerfile .`



Docker Compose configuration is provided in `docker-compose.yml`.



## 8. Kubernetes Deployment



The Kubernetes namespace is:



`scm-4267`



Deployment manifests are located in the `k8s` directory:



- `k8s/inventory.yaml`

- `k8s/order.yaml`



Create the namespace:



`kubectl create namespace scm-4267`



Create the JWT Kubernetes Secret from the local `.env` file:



`kubectl create secret generic order-jwt-secret --from-env-file=.env -n scm-4267`



Apply the deployment manifests:



`kubectl apply -f k8s/inventory.yaml`



`kubectl apply -f k8s/order.yaml`



Check deployments and pods:



`kubectl get deployments -n scm-4267`



`kubectl get pods -n scm-4267`



The OrderService can be accessed locally using port forwarding:



`kubectl port-forward -n scm-4267 service/order-service 5183:5182`



## 9. Automated Testing



The automated test script is located at:



`tests/smoke-tests.ps1`



Run the tests using:



`powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\\tests\\smoke-tests.ps1`



The smoke tests cover:



- Admin login.

- REST GET operations.

- REST order creation.

- REST order retrieval.

- REST order update.

- Business rule validation.

- Non-admin authorization rejection.

- Invalid JWT rejection.

- SOAP WSDL validation.
- SOAP valid availability response.
- SOAP invalid resource fault.
- Missing JWT rejection.
- Insufficient inventory capacity rejection.
- Rejected order leaves state unchanged.
- REST DELETE operation.

All 15 automated smoke tests passed successfully.