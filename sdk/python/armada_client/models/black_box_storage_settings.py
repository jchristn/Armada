from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_azure_blob_settings import BlackBoxAzureBlobSettings
    from ..models.black_box_cifs_settings import BlackBoxCifsSettings
    from ..models.black_box_disk_settings import BlackBoxDiskSettings
    from ..models.black_box_google_cloud_settings import BlackBoxGoogleCloudSettings
    from ..models.black_box_nfs_settings import BlackBoxNfsSettings
    from ..models.black_box_s3_settings import BlackBoxS3Settings


T = TypeVar("T", bound="BlackBoxStorageSettings")

_WIRE_NAMES = camel_names(
    "Target",
    "KeyPrefix",
    "Compress",
    "MaxEvidenceObjectBytes",
    "MaxEntryBytes",
    "FallbackToDatabase",
    "Disk",
    "S3",
    "AzureBlob",
    "GoogleCloud",
    "Cifs",
    "Nfs",
)


@_attrs_define
class BlackBoxStorageSettings:
    """
    Attributes:
        target (BlackBoxStorageTargetEnum):
        key_prefix (str):
        compress (bool):
        max_evidence_object_bytes (int):
        max_entry_bytes (int):
        fallback_to_database (bool):
        disk (BlackBoxDiskSettings):
        s3 (BlackBoxS3Settings):
        azure_blob (BlackBoxAzureBlobSettings):
        google_cloud (BlackBoxGoogleCloudSettings):
        cifs (BlackBoxCifsSettings):
        nfs (BlackBoxNfsSettings):
    """

    target: BlackBoxStorageTargetEnum
    key_prefix: str
    compress: bool
    max_evidence_object_bytes: int
    max_entry_bytes: int
    fallback_to_database: bool
    disk: BlackBoxDiskSettings
    s3: BlackBoxS3Settings
    azure_blob: BlackBoxAzureBlobSettings
    google_cloud: BlackBoxGoogleCloudSettings
    cifs: BlackBoxCifsSettings
    nfs: BlackBoxNfsSettings
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        target = self.target.value

        key_prefix = self.key_prefix

        compress = self.compress

        max_evidence_object_bytes = self.max_evidence_object_bytes

        max_entry_bytes = self.max_entry_bytes

        fallback_to_database = self.fallback_to_database

        disk = self.disk.to_dict()

        s3 = self.s3.to_dict()

        azure_blob = self.azure_blob.to_dict()

        google_cloud = self.google_cloud.to_dict()

        cifs = self.cifs.to_dict()

        nfs = self.nfs.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Target": target,
                "KeyPrefix": key_prefix,
                "Compress": compress,
                "MaxEvidenceObjectBytes": max_evidence_object_bytes,
                "MaxEntryBytes": max_entry_bytes,
                "FallbackToDatabase": fallback_to_database,
                "Disk": disk,
                "S3": s3,
                "AzureBlob": azure_blob,
                "GoogleCloud": google_cloud,
                "Cifs": cifs,
                "Nfs": nfs,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_azure_blob_settings import BlackBoxAzureBlobSettings  # noqa: PLC0415
        from ..models.black_box_cifs_settings import BlackBoxCifsSettings  # noqa: PLC0415
        from ..models.black_box_disk_settings import BlackBoxDiskSettings  # noqa: PLC0415
        from ..models.black_box_google_cloud_settings import BlackBoxGoogleCloudSettings  # noqa: PLC0415
        from ..models.black_box_nfs_settings import BlackBoxNfsSettings  # noqa: PLC0415
        from ..models.black_box_s3_settings import BlackBoxS3Settings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        target = BlackBoxStorageTargetEnum(d.pop("Target"))

        key_prefix = d.pop("KeyPrefix")

        compress = d.pop("Compress")

        max_evidence_object_bytes = d.pop("MaxEvidenceObjectBytes")

        max_entry_bytes = d.pop("MaxEntryBytes")

        fallback_to_database = d.pop("FallbackToDatabase")

        disk = BlackBoxDiskSettings.from_dict(d.pop("Disk"))

        s3 = BlackBoxS3Settings.from_dict(d.pop("S3"))

        azure_blob = BlackBoxAzureBlobSettings.from_dict(d.pop("AzureBlob"))

        google_cloud = BlackBoxGoogleCloudSettings.from_dict(d.pop("GoogleCloud"))

        cifs = BlackBoxCifsSettings.from_dict(d.pop("Cifs"))

        nfs = BlackBoxNfsSettings.from_dict(d.pop("Nfs"))

        black_box_storage_settings = cls(
            target=target,
            key_prefix=key_prefix,
            compress=compress,
            max_evidence_object_bytes=max_evidence_object_bytes,
            max_entry_bytes=max_entry_bytes,
            fallback_to_database=fallback_to_database,
            disk=disk,
            s3=s3,
            azure_blob=azure_blob,
            google_cloud=google_cloud,
            cifs=cifs,
            nfs=nfs,
        )

        black_box_storage_settings.additional_properties = d
        return black_box_storage_settings

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
