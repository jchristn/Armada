from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.registry_version_state_enum import RegistryVersionStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.registry_file import RegistryFile


T = TypeVar("T", bound="RegistryProbeResult")

_WIRE_NAMES = camel_names(
    "RegistryId",
    "Package",
    "Version",
    "State",
    "Files",
    "RemovedForever",
    "UsedCredential",
    "Message",
    "CheckedUtc",
    "Digest",
    "PackageExists",
)


@_attrs_define
class RegistryProbeResult:
    """
    Attributes:
        registry_id (str):
        package (str):
        version (str):
        state (RegistryVersionStateEnum):
        files (list[RegistryFile]):
        removed_forever (bool):
        used_credential (bool):
        message (str):
        checked_utc (datetime.datetime):
        digest (None | str | Unset):
        package_exists (bool | None | Unset):
    """

    registry_id: str
    package: str
    version: str
    state: RegistryVersionStateEnum
    files: list[RegistryFile]
    removed_forever: bool
    used_credential: bool
    message: str
    checked_utc: datetime.datetime
    digest: None | str | Unset = UNSET
    package_exists: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        registry_id = self.registry_id

        package = self.package

        version = self.version

        state = self.state.value

        files = []
        for files_item_data in self.files:
            files_item = files_item_data.to_dict()
            files.append(files_item)

        removed_forever = self.removed_forever

        used_credential = self.used_credential

        message = self.message

        checked_utc = utc_text(self.checked_utc)

        digest: None | str | Unset
        if isinstance(self.digest, Unset):
            digest = UNSET
        else:
            digest = self.digest

        package_exists: bool | None | Unset
        if isinstance(self.package_exists, Unset):
            package_exists = UNSET
        else:
            package_exists = self.package_exists

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RegistryId": registry_id,
                "Package": package,
                "Version": version,
                "State": state,
                "Files": files,
                "RemovedForever": removed_forever,
                "UsedCredential": used_credential,
                "Message": message,
                "CheckedUtc": checked_utc,
            }
        )
        if digest is not UNSET:
            field_dict["Digest"] = digest
        if package_exists is not UNSET:
            field_dict["PackageExists"] = package_exists

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.registry_file import RegistryFile  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        registry_id = d.pop("RegistryId")

        package = d.pop("Package")

        version = d.pop("Version")

        state = RegistryVersionStateEnum(d.pop("State"))

        files = []
        _files = d.pop("Files")
        for files_item_data in _files:
            files_item = RegistryFile.from_dict(files_item_data)

            files.append(files_item)

        removed_forever = d.pop("RemovedForever")

        used_credential = d.pop("UsedCredential")

        message = d.pop("Message")

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        def _parse_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        digest = _parse_digest(d.pop("Digest", UNSET))

        def _parse_package_exists(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        package_exists = _parse_package_exists(d.pop("PackageExists", UNSET))

        registry_probe_result = cls(
            registry_id=registry_id,
            package=package,
            version=version,
            state=state,
            files=files,
            removed_forever=removed_forever,
            used_credential=used_credential,
            message=message,
            checked_utc=checked_utc,
            digest=digest,
            package_exists=package_exists,
        )

        registry_probe_result.additional_properties = d
        return registry_probe_result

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
