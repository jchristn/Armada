from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.registry_key_state_enum import RegistryKeyStateEnum
from ..models.registry_kind_enum import RegistryKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.registry_key_status import RegistryKeyStatus
    from ..models.registry_package import RegistryPackage


T = TypeVar("T", bound="PackageRegistry")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Kind",
    "Url",
    "KeyState",
    "Brokered",
    "Enabled",
    "CreatedUtc",
    "LastUpdateUtc",
    "Packages",
    "PublishUrl",
    "KeyPageUrl",
    "SecretId",
    "KeyReach",
    "KeyIssuedUtc",
    "KeyExpiresUtc",
    "KeySuspectReason",
    "Key",
)


@_attrs_define
class PackageRegistry:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        kind (RegistryKindEnum):
        url (str):
        key_state (RegistryKeyStateEnum):
        brokered (bool):
        enabled (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        packages (list[RegistryPackage]):
        publish_url (None | str | Unset):
        key_page_url (None | str | Unset):
        secret_id (None | str | Unset):
        key_reach (None | str | Unset):
        key_issued_utc (datetime.datetime | None | Unset):
        key_expires_utc (datetime.datetime | None | Unset):
        key_suspect_reason (None | str | Unset):
        key (None | RegistryKeyStatus | Unset):
    """

    id: str
    tenant_id: str
    name: str
    kind: RegistryKindEnum
    url: str
    key_state: RegistryKeyStateEnum
    brokered: bool
    enabled: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    packages: list[RegistryPackage]
    publish_url: None | str | Unset = UNSET
    key_page_url: None | str | Unset = UNSET
    secret_id: None | str | Unset = UNSET
    key_reach: None | str | Unset = UNSET
    key_issued_utc: datetime.datetime | None | Unset = UNSET
    key_expires_utc: datetime.datetime | None | Unset = UNSET
    key_suspect_reason: None | str | Unset = UNSET
    key: None | RegistryKeyStatus | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.registry_key_status import RegistryKeyStatus  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        kind = self.kind.value

        url = self.url

        key_state = self.key_state.value

        brokered = self.brokered

        enabled = self.enabled

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        packages = []
        for packages_item_data in self.packages:
            packages_item = packages_item_data.to_dict()
            packages.append(packages_item)

        publish_url: None | str | Unset
        if isinstance(self.publish_url, Unset):
            publish_url = UNSET
        else:
            publish_url = self.publish_url

        key_page_url: None | str | Unset
        if isinstance(self.key_page_url, Unset):
            key_page_url = UNSET
        else:
            key_page_url = self.key_page_url

        secret_id: None | str | Unset
        if isinstance(self.secret_id, Unset):
            secret_id = UNSET
        else:
            secret_id = self.secret_id

        key_reach: None | str | Unset
        if isinstance(self.key_reach, Unset):
            key_reach = UNSET
        else:
            key_reach = self.key_reach

        key_issued_utc: None | str | Unset
        if isinstance(self.key_issued_utc, Unset):
            key_issued_utc = UNSET
        elif isinstance(self.key_issued_utc, datetime.datetime):
            key_issued_utc = utc_text(self.key_issued_utc)
        else:
            key_issued_utc = self.key_issued_utc

        key_expires_utc: None | str | Unset
        if isinstance(self.key_expires_utc, Unset):
            key_expires_utc = UNSET
        elif isinstance(self.key_expires_utc, datetime.datetime):
            key_expires_utc = utc_text(self.key_expires_utc)
        else:
            key_expires_utc = self.key_expires_utc

        key_suspect_reason: None | str | Unset
        if isinstance(self.key_suspect_reason, Unset):
            key_suspect_reason = UNSET
        else:
            key_suspect_reason = self.key_suspect_reason

        key: dict[str, Any] | None | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        elif isinstance(self.key, RegistryKeyStatus):
            key = self.key.to_dict()
        else:
            key = self.key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Kind": kind,
                "Url": url,
                "KeyState": key_state,
                "Brokered": brokered,
                "Enabled": enabled,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Packages": packages,
            }
        )
        if publish_url is not UNSET:
            field_dict["PublishUrl"] = publish_url
        if key_page_url is not UNSET:
            field_dict["KeyPageUrl"] = key_page_url
        if secret_id is not UNSET:
            field_dict["SecretId"] = secret_id
        if key_reach is not UNSET:
            field_dict["KeyReach"] = key_reach
        if key_issued_utc is not UNSET:
            field_dict["KeyIssuedUtc"] = key_issued_utc
        if key_expires_utc is not UNSET:
            field_dict["KeyExpiresUtc"] = key_expires_utc
        if key_suspect_reason is not UNSET:
            field_dict["KeySuspectReason"] = key_suspect_reason
        if key is not UNSET:
            field_dict["Key"] = key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.registry_key_status import RegistryKeyStatus  # noqa: PLC0415
        from ..models.registry_package import RegistryPackage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        kind = RegistryKindEnum(d.pop("Kind"))

        url = d.pop("Url")

        key_state = RegistryKeyStateEnum(d.pop("KeyState"))

        brokered = d.pop("Brokered")

        enabled = d.pop("Enabled")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        packages = []
        _packages = d.pop("Packages")
        for packages_item_data in _packages:
            packages_item = RegistryPackage.from_dict(packages_item_data)

            packages.append(packages_item)

        def _parse_publish_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_url = _parse_publish_url(d.pop("PublishUrl", UNSET))

        def _parse_key_page_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_page_url = _parse_key_page_url(d.pop("KeyPageUrl", UNSET))

        def _parse_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_id = _parse_secret_id(d.pop("SecretId", UNSET))

        def _parse_key_reach(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_reach = _parse_key_reach(d.pop("KeyReach", UNSET))

        def _parse_key_issued_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                key_issued_utc_type_0 = datetime.datetime.fromisoformat(data)

                return key_issued_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        key_issued_utc = _parse_key_issued_utc(d.pop("KeyIssuedUtc", UNSET))

        def _parse_key_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                key_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return key_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        key_expires_utc = _parse_key_expires_utc(d.pop("KeyExpiresUtc", UNSET))

        def _parse_key_suspect_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_suspect_reason = _parse_key_suspect_reason(d.pop("KeySuspectReason", UNSET))

        def _parse_key(data: object) -> None | RegistryKeyStatus | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                key_type_0 = RegistryKeyStatus.from_dict(data)

                return key_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RegistryKeyStatus | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        package_registry = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            kind=kind,
            url=url,
            key_state=key_state,
            brokered=brokered,
            enabled=enabled,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            packages=packages,
            publish_url=publish_url,
            key_page_url=key_page_url,
            secret_id=secret_id,
            key_reach=key_reach,
            key_issued_utc=key_issued_utc,
            key_expires_utc=key_expires_utc,
            key_suspect_reason=key_suspect_reason,
            key=key,
        )

        package_registry.additional_properties = d
        return package_registry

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
