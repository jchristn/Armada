from ..enums import OpenStrEnum


class WorkflowInputReferenceProviderEnum(OpenStrEnum):
    AWS_SECRETS_MANAGER = "AwsSecretsManager"
    AZURE_KEY_VAULT_SECRET = "AzureKeyVaultSecret"
    DIRECTORY_PATH = "DirectoryPath"
    ENVIRONMENT_VARIABLE = "EnvironmentVariable"
    FILE_PATH = "FilePath"
    HASHI_CORP_VAULT = "HashiCorpVault"
    ONE_PASSWORD = "OnePassword"
    VAULT_SECRET = "VaultSecret"
