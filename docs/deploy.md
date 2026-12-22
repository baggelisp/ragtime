# Deploy to Azure

Deployment is off until you set the repository variable `AZURE_DEPLOY_ENABLED` to `true`.

| Resource | Notes |
|---|---|
| Container Apps | 0 to 1 replica, 0.5 vCPU, 1 GiB, image from GHCR |
| Azure SQL | Free offer, serverless, Microsoft Entra authentication only |
| Azure OpenAI | `disableLocalAuth`, one chat and one embedding deployment |
| Managed identity | May call the models, read the one secret and use the database |
| Key Vault | Application Insights connection string |
| Log Analytics, Application Insights | Daily ingestion cap |
| Budget | Mail at 80 % spent and at a forecast of 100 % |

## Check the chat model first

The default is `gpt-4o-mini` (`2024-07-18`). Microsoft has
[deprecated it](https://learn.microsoft.com/azure/foundry/openai/concepts/model-retirement-schedule):
only a subscription that has deployed this version before can still create a deployment, and it
retires on 2027-04-14. On any other subscription the first deployment fails. Choose a model that
is generally available, check that the app still answers within its output token cap with it, and
set `CHAT_MODEL_NAME` and `CHAT_MODEL_VERSION` (environment variables for the first deployment,
repository variables afterwards).

```bash
az cognitiveservices model list --location swedencentral \
  --query "[?model.format=='OpenAI'].{name:model.name, version:model.version, stage:model.lifecycleStatus}" -o table
```

## Bootstrap

You need the Azure CLI (2.53 or later), the GitHub CLI, [go-sqlcmd](https://github.com/microsoft/go-sqlcmd),
Owner on the subscription and admin on the repository. Run everything from the repository root, in
one shell.

### 1. Resource group

```bash
az login
az account set --subscription "<subscription id>"

export REPO=baggelisp/ragtime
export RG=ragtime
export LOCATION=swedencentral

for namespace in Microsoft.App Microsoft.CognitiveServices Microsoft.Consumption Microsoft.Insights \
  Microsoft.KeyVault Microsoft.ManagedIdentity Microsoft.OperationalInsights Microsoft.Sql; do
  az provider register --namespace "$namespace" --wait
done

az group create --name "$RG" --location "$LOCATION"
RG_ID=$(az group show --name "$RG" --query id -o tsv)
```

### 2. App registration for GitHub OIDC

No secret is created. GitHub signs a token, and Azure accepts it only from the `production`
environment of this repository.

```bash
APP_ID=$(az ad app create --display-name ragtime-deploy --query appId -o tsv)
az ad sp create --id "$APP_ID"
SP_ID=$(az ad sp show --id "$APP_ID" --query id -o tsv)

# Newer repositories put numeric ids in the subject (repo:owner@1/name@2), so ask GitHub for it.
SUBJECT=$(gh api "repos/$REPO/actions/oidc/customization/sub" --jq ".sub_claim_prefix // \"repo:$REPO\"")

az ad app federated-credential create --id "$APP_ID" --parameters "{
  \"name\": \"github-production\",
  \"issuer\": \"https://token.actions.githubusercontent.com\",
  \"subject\": \"$SUBJECT:environment:production\",
  \"audiences\": [\"api://AzureADTokenExchange\"]
}"
```

### 3. Roles of the deploy identity

Both are limited to the resource group. The second one lets the workflow assign the two roles the
template needs (Cognitive Services OpenAI User and Key Vault Secrets User) to service principals,
and nothing else.

```bash
az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal \
  --role Contributor --scope "$RG_ID"

ROLES="5e0bd9bd-7b93-4f28-af87-19fc36ad61bd, 4633458b-17de-408a-b874-0445c86b69e6"

az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal \
  --role "Role Based Access Control Administrator" --scope "$RG_ID" \
  --condition-version "2.0" --condition "
((!(ActionMatches{'Microsoft.Authorization/roleAssignments/write'}))
 OR (@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ROLES}
     AND @Request[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {'ServicePrincipal'}))
AND
((!(ActionMatches{'Microsoft.Authorization/roleAssignments/delete'}))
 OR (@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ROLES}
     AND @Resource[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {'ServicePrincipal'}))"
```

### 4. First deployment, without the app

The app cannot start before its identity has a database user, so it is left out.

```bash
export SQL_ADMIN_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
export SQL_ADMIN_LOGIN=$(az ad signed-in-user show --query userPrincipalName -o tsv)
export BUDGET_EMAIL="<you@example.com>"
export BUDGET_START_DATE=$(date -u +%Y-%m-01)

az deployment group create --name bootstrap --resource-group "$RG" \
  --parameters infra/main.bicepparam --parameters deployApp=false
```

Optional variables: `BUDGET_AMOUNT` (default 10, in the billing currency), `CHAT_MODEL_NAME`,
`CHAT_MODEL_VERSION`, `EMBEDDING_MODEL_NAME`, `EMBEDDING_MODEL_VERSION`. Keep
`BUDGET_START_DATE` as it is from now on; Azure does not accept a moved start date.

### 5. Database user for the managed identity

The app signs in to SQL as its managed identity and needs three database roles:

| Role | Why |
|---|---|
| `db_datareader` | Read documents and passages |
| `db_datawriter` | Store and delete them |
| `db_ddladmin` | The container applies the EF Core migrations on startup, which creates and alters tables and indexes |

It is not `db_owner`: it cannot manage users or permissions, or drop the database.

```bash
output() { az deployment group show -g "$RG" -n bootstrap --query "properties.outputs.$1.value" -o tsv; }
SERVER=$(output sqlServerName)
FQDN=$(output sqlServerFqdn)
DATABASE=$(output databaseName)
IDENTITY=$(output identityName)

# Open the server to your own address only while you run this.
MY_IP=$(curl -s https://api.ipify.org)
az sql server firewall-rule create -g "$RG" --server "$SERVER" --name bootstrap \
  --start-ip-address "$MY_IP" --end-ip-address "$MY_IP"

sqlcmd -S "tcp:$FQDN,1433" -d "$DATABASE" --authentication-method=ActiveDirectoryDefault -b -l 60 -Q "
CREATE USER [$IDENTITY] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [$IDENTITY];
ALTER ROLE db_datawriter ADD MEMBER [$IDENTITY];
ALTER ROLE db_ddladmin ADD MEMBER [$IDENTITY];"

az sql server firewall-rule delete -g "$RG" --server "$SERVER" --name bootstrap
```

### 6. GitHub settings

Create the `production` environment and allow only `main` to use it.

```bash
gh api -X PUT "repos/$REPO/environments/production" \
  -F "deployment_branch_policy[protected_branches]=false" \
  -F "deployment_branch_policy[custom_branch_policies]=true"
gh api -X POST "repos/$REPO/environments/production/deployment-branch-policies" -f name=main

gh variable set AZURE_CLIENT_ID --repo "$REPO" --body "$APP_ID"
gh variable set AZURE_TENANT_ID --repo "$REPO" --body "$(az account show --query tenantId -o tsv)"
gh variable set AZURE_SUBSCRIPTION_ID --repo "$REPO" --body "$(az account show --query id -o tsv)"
gh variable set AZURE_RESOURCE_GROUP --repo "$REPO" --body "$RG"
gh variable set SQL_ADMIN_OBJECT_ID --repo "$REPO" --body "$SQL_ADMIN_OBJECT_ID"
gh variable set BUDGET_START_DATE --repo "$REPO" --body "$BUDGET_START_DATE"

# Secrets only so that the addresses do not show up in public logs.
gh secret set SQL_ADMIN_LOGIN --repo "$REPO" --body "$SQL_ADMIN_LOGIN"
gh secret set BUDGET_EMAIL --repo "$REPO" --body "$BUDGET_EMAIL"
```

Set any optional variable you used in step 4 the same way, or the next deployment returns to the
default.

### 7. Turn it on

```bash
gh variable set AZURE_DEPLOY_ENABLED --repo "$REPO" --body true
gh workflow run Deploy --repo "$REPO" --ref main
```

GHCR creates the package as private, so the first run fails when Container Apps pulls the image.
Make it public once (your profile → Packages → `ragtime` → Package settings → Change visibility),
then run `gh run rerun <run id> --failed`.

From then on every push to `main` that passes CI is deployed. The workflow waits for the new
revision and then calls `/health`.

## Costs

Azure OpenAI is the part that always costs money: you pay per token, for questions and for
embedding uploads. The rest is meant to stay within free amounts for a demo with little traffic.
Check the current prices for your region.

| Part | What to watch |
|---|---|
| Azure OpenAI | The app limits questions, agent turns and uploads per address and in total over a day (`RateLimits:QuestionsPerDayTotal`, `AgentModelCallsPerDayTotal`, `UploadsPerDayTotal`). An agent turn counts as one question and makes up to 13 model calls, which count in the agent total (400 a day). The deployment capacities cap the rate of spending |
| Azure SQL | 100,000 vCore-seconds and 32 GB a month free. At the 0.5 vCore minimum that is about 55 hours awake. When it is used up the database pauses until next month and the site stops working |
| Container Apps | Nothing runs while nobody visits. The monthly free grant covers about 100 hours of one 0.5 vCPU replica |
| Log Analytics | 0.2 GB a day at most (`logDailyCapGb`) |
| Key Vault | Charged per operation, a negligible amount here |

The budget only sends mail. It stops nothing.

The deployment reads at most 200,000 characters of a document (`Documents__MaxExtractedCharacters` in
`infra/modules/app.bicep`), less than the app's own default, to keep the database and the embedding bill small. A
document with more text ends as failed.

An uptime monitor or a steady crawler keeps the app and the database awake and uses up the free
amounts. The first visit after a quiet period takes up to about a minute, while a replica starts
and the database resumes.

## Turn it off

Stop new deployments:

```bash
gh variable set AZURE_DEPLOY_ENABLED --repo "$REPO" --body false
```

Take the site offline but keep the data (the next deployment brings it back):

```bash
az containerapp ingress disable --resource-group "$RG" --name ca-ragtime
```

Remove everything, including the data:

```bash
az group delete --name "$RG"
az ad app delete --id "$APP_ID"

# Both services keep deleted resources for a while, which blocks reusing their names.
az cognitiveservices account list-deleted -o table
az cognitiveservices account purge --resource-group "$RG" --location "$LOCATION" --name "<oai-ragtime-...>"
az keyvault purge --name "<kv-...>"
```
