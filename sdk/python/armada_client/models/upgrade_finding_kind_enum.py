from ..enums import OpenStrEnum


class UpgradeFindingKindEnum(OpenStrEnum):
    AUTO_APPROVE = "AutoApprove"
    BACKUP = "Backup"
    CAPTAIN_PREFERENCE = "CaptainPreference"
    CAPTAIN_RESTRICTION = "CaptainRestriction"
    CLIENT = "Client"
    DEFAULT_CREDENTIAL = "DefaultCredential"
    DEFAULT_CREDENTIAL_RETIRED = "DefaultCredentialRetired"
    MUX_DIRECTORY = "MuxDirectory"
    NAME_AMBIGUOUS = "NameAmbiguous"
    NAME_NOT_RESOLVED = "NameNotResolved"
    PERSONA_RENAMED = "PersonaRenamed"
    PERSONA_TENANT_ASSIGNED = "PersonaTenantAssigned"
    PROJECT_PROFILE = "ProjectProfile"
    SCHEMA = "Schema"
    SETTING = "Setting"
    SETTINGS_TEMPLATE = "SettingsTemplate"
    SYSTEM_TENANT_MOVED = "SystemTenantMoved"
    TOKENS_IN_BACKUP = "TokensInBackup"
