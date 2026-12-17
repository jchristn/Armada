from ..enums import OpenStrEnum


class BlackBoxStorageTargetEnum(OpenStrEnum):
    AZURE_BLOB = "AzureBlob"
    CIFS = "Cifs"
    DATABASE = "Database"
    DISK = "Disk"
    GOOGLE_CLOUD = "GoogleCloud"
    NFS = "Nfs"
    S3 = "S3"
    UNKNOWN = "Unknown"
