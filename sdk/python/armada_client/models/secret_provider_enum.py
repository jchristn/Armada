from ..enums import OpenStrEnum


class SecretProviderEnum(OpenStrEnum):
    AWS_SECRETS_MANAGER = "AwsSecretsManager"
    AZURE_KEY_VAULT_SECRET = "AzureKeyVaultSecret"
    ENVIRONMENT_VARIABLE = "EnvironmentVariable"
    FILE_PATH = "FilePath"
    HASHI_CORP_VAULT = "HashiCorpVault"
    LEASE_COMMAND = "LeaseCommand"
    LEASE_TOKEN_EXCHANGE = "LeaseTokenExchange"
    ONE_PASSWORD = "OnePassword"
    STORED = "Stored"
