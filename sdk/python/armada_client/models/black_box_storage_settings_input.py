from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_azure_blob_settings_input import BlackBoxAzureBlobSettingsInput
    from ..models.black_box_cifs_settings_input import BlackBoxCifsSettingsInput
    from ..models.black_box_disk_settings_input import BlackBoxDiskSettingsInput
    from ..models.black_box_google_cloud_settings_input import BlackBoxGoogleCloudSettingsInput
    from ..models.black_box_nfs_settings_input import BlackBoxNfsSettingsInput
    from ..models.black_box_s3_settings_input import BlackBoxS3SettingsInput


T = TypeVar("T", bound="BlackBoxStorageSettingsInput")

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
class BlackBoxStorageSettingsInput:
    """
    Attributes:
        target (BlackBoxStorageTargetEnum | Unset):
        key_prefix (str | Unset):
        compress (bool | Unset):
        max_evidence_object_bytes (int | Unset):
        max_entry_bytes (int | Unset):
        fallback_to_database (bool | Unset):
        disk (BlackBoxDiskSettingsInput | Unset):
        s3 (BlackBoxS3SettingsInput | Unset):
        azure_blob (BlackBoxAzureBlobSettingsInput | Unset):
        google_cloud (BlackBoxGoogleCloudSettingsInput | Unset):
        cifs (BlackBoxCifsSettingsInput | Unset):
        nfs (BlackBoxNfsSettingsInput | Unset):
    """

    target: BlackBoxStorageTargetEnum | Unset = UNSET
    key_prefix: str | Unset = UNSET
    compress: bool | Unset = UNSET
    max_evidence_object_bytes: int | Unset = UNSET
    max_entry_bytes: int | Unset = UNSET
    fallback_to_database: bool | Unset = UNSET
    disk: BlackBoxDiskSettingsInput | Unset = UNSET
    s3: BlackBoxS3SettingsInput | Unset = UNSET
    azure_blob: BlackBoxAzureBlobSettingsInput | Unset = UNSET
    google_cloud: BlackBoxGoogleCloudSettingsInput | Unset = UNSET
    cifs: BlackBoxCifsSettingsInput | Unset = UNSET
    nfs: BlackBoxNfsSettingsInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        target: str | Unset = UNSET
        if not isinstance(self.target, Unset):
            target = self.target.value

        key_prefix = self.key_prefix

        compress = self.compress

        max_evidence_object_bytes = self.max_evidence_object_bytes

        max_entry_bytes = self.max_entry_bytes

        fallback_to_database = self.fallback_to_database

        disk: dict[str, Any] | Unset = UNSET
        if not isinstance(self.disk, Unset):
            disk = self.disk.to_dict()

        s3: dict[str, Any] | Unset = UNSET
        if not isinstance(self.s3, Unset):
            s3 = self.s3.to_dict()

        azure_blob: dict[str, Any] | Unset = UNSET
        if not isinstance(self.azure_blob, Unset):
            azure_blob = self.azure_blob.to_dict()

        google_cloud: dict[str, Any] | Unset = UNSET
        if not isinstance(self.google_cloud, Unset):
            google_cloud = self.google_cloud.to_dict()

        cifs: dict[str, Any] | Unset = UNSET
        if not isinstance(self.cifs, Unset):
            cifs = self.cifs.to_dict()

        nfs: dict[str, Any] | Unset = UNSET
        if not isinstance(self.nfs, Unset):
            nfs = self.nfs.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if target is not UNSET:
            field_dict["Target"] = target
        if key_prefix is not UNSET:
            field_dict["KeyPrefix"] = key_prefix
        if compress is not UNSET:
            field_dict["Compress"] = compress
        if max_evidence_object_bytes is not UNSET:
            field_dict["MaxEvidenceObjectBytes"] = max_evidence_object_bytes
        if max_entry_bytes is not UNSET:
            field_dict["MaxEntryBytes"] = max_entry_bytes
        if fallback_to_database is not UNSET:
            field_dict["FallbackToDatabase"] = fallback_to_database
        if disk is not UNSET:
            field_dict["Disk"] = disk
        if s3 is not UNSET:
            field_dict["S3"] = s3
        if azure_blob is not UNSET:
            field_dict["AzureBlob"] = azure_blob
        if google_cloud is not UNSET:
            field_dict["GoogleCloud"] = google_cloud
        if cifs is not UNSET:
            field_dict["Cifs"] = cifs
        if nfs is not UNSET:
            field_dict["Nfs"] = nfs

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_azure_blob_settings_input import BlackBoxAzureBlobSettingsInput  # noqa: PLC0415
        from ..models.black_box_cifs_settings_input import BlackBoxCifsSettingsInput  # noqa: PLC0415
        from ..models.black_box_disk_settings_input import BlackBoxDiskSettingsInput  # noqa: PLC0415
        from ..models.black_box_google_cloud_settings_input import BlackBoxGoogleCloudSettingsInput  # noqa: PLC0415
        from ..models.black_box_nfs_settings_input import BlackBoxNfsSettingsInput  # noqa: PLC0415
        from ..models.black_box_s3_settings_input import BlackBoxS3SettingsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _target = d.pop("Target", UNSET)
        target: BlackBoxStorageTargetEnum | Unset
        if isinstance(_target, Unset):
            target = UNSET
        else:
            target = BlackBoxStorageTargetEnum(_target)

        key_prefix = d.pop("KeyPrefix", UNSET)

        compress = d.pop("Compress", UNSET)

        max_evidence_object_bytes = d.pop("MaxEvidenceObjectBytes", UNSET)

        max_entry_bytes = d.pop("MaxEntryBytes", UNSET)

        fallback_to_database = d.pop("FallbackToDatabase", UNSET)

        _disk = d.pop("Disk", UNSET)
        disk: BlackBoxDiskSettingsInput | Unset
        if isinstance(_disk, Unset):
            disk = UNSET
        else:
            disk = BlackBoxDiskSettingsInput.from_dict(_disk)

        _s3 = d.pop("S3", UNSET)
        s3: BlackBoxS3SettingsInput | Unset
        if isinstance(_s3, Unset):
            s3 = UNSET
        else:
            s3 = BlackBoxS3SettingsInput.from_dict(_s3)

        _azure_blob = d.pop("AzureBlob", UNSET)
        azure_blob: BlackBoxAzureBlobSettingsInput | Unset
        if isinstance(_azure_blob, Unset):
            azure_blob = UNSET
        else:
            azure_blob = BlackBoxAzureBlobSettingsInput.from_dict(_azure_blob)

        _google_cloud = d.pop("GoogleCloud", UNSET)
        google_cloud: BlackBoxGoogleCloudSettingsInput | Unset
        if isinstance(_google_cloud, Unset):
            google_cloud = UNSET
        else:
            google_cloud = BlackBoxGoogleCloudSettingsInput.from_dict(_google_cloud)

        _cifs = d.pop("Cifs", UNSET)
        cifs: BlackBoxCifsSettingsInput | Unset
        if isinstance(_cifs, Unset):
            cifs = UNSET
        else:
            cifs = BlackBoxCifsSettingsInput.from_dict(_cifs)

        _nfs = d.pop("Nfs", UNSET)
        nfs: BlackBoxNfsSettingsInput | Unset
        if isinstance(_nfs, Unset):
            nfs = UNSET
        else:
            nfs = BlackBoxNfsSettingsInput.from_dict(_nfs)

        black_box_storage_settings_input = cls(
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

        black_box_storage_settings_input.additional_properties = d
        return black_box_storage_settings_input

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
