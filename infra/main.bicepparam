using './main.bicep'

// Values come from environment variables, so the repository holds no names or addresses. The deploy workflow sets
// them from repository variables, which are empty strings when unset.
var chatModel = readEnvironmentVariable('CHAT_MODEL_NAME', '')
var chatVersion = readEnvironmentVariable('CHAT_MODEL_VERSION', '')
var embeddingModel = readEnvironmentVariable('EMBEDDING_MODEL_NAME', '')
var embeddingVersion = readEnvironmentVariable('EMBEDDING_MODEL_VERSION', '')
var amount = readEnvironmentVariable('BUDGET_AMOUNT', '')

param sqlAdminLogin = readEnvironmentVariable('SQL_ADMIN_LOGIN')
param sqlAdminObjectId = readEnvironmentVariable('SQL_ADMIN_OBJECT_ID')
param budgetEmail = readEnvironmentVariable('BUDGET_EMAIL')
param budgetStartDate = readEnvironmentVariable('BUDGET_START_DATE')
param budgetAmount = empty(amount) ? 10 : int(amount)

param chatModelName = empty(chatModel) ? 'gpt-4o-mini' : chatModel
param chatModelVersion = empty(chatVersion) ? '2024-07-18' : chatVersion
param embeddingModelName = empty(embeddingModel) ? 'text-embedding-3-small' : embeddingModel
param embeddingModelVersion = empty(embeddingVersion) ? '1' : embeddingVersion
