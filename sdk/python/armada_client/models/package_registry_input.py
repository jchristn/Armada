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
    from ..models.registry_key_status_input import RegistryKeyStatusInput
    from ..models.registry_package_input import RegistryPackageInput


T = TypeVar("T", bound="PackageRegistryInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Kind",
    "Url",
    "PublishUrl",
    "KeyPageUrl",
    "SecretId",
    "KeyReach",
    "KeyIssuedUtc",
    "KeyExpiresUtc",
    "KeyState",
    "KeySuspectReason",
    "Brokered",
    "Enabled",
    "CreatedUtc",
    "LastUpdateUtc",
    "Packages",
    "Key",
)


@_attrs_define
class PackageRegistryInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (str | Unset):
        name (str | Unset):
        kind (RegistryKindEnum | Unset):
        url (str | Unset):
        publish_url (None | str | Unset):
        key_page_url (None | str | Unset):
        secret_id (None | str | Unset):
        key_reach (None | str | Unset):
        key_issued_utc (datetime.datetime | None | Unset):
        key_expires_utc (datetime.datetime | None | Unset):
        key_state (RegistryKeyStateEnum | Unset):
        key_suspect_reason (None | str | Unset):
        brokered (bool | Unset):
        enabled (bool | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
        packages (list[RegistryPackageInput] | Unset):
        key (None | RegistryKeyStatusInput | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: str | Unset = UNSET
    name: str | Unset = UNSET
    kind: RegistryKindEnum | Unset = UNSET
    url: str | Unset = UNSET
    publish_url: None | str | Unset = UNSET
    key_page_url: None | str | Unset = UNSET
    secret_id: None | str | Unset = UNSET
    key_reach: None | str | Unset = UNSET
    key_issued_utc: datetime.datetime | None | Unset = UNSET
    key_expires_utc: datetime.datetime | None | Unset = UNSET
    key_state: RegistryKeyStateEnum | Unset = UNSET
    key_suspect_reason: None | str | Unset = UNSET
    brokered: bool | Unset = UNSET
    enabled: bool | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    packages: list[RegistryPackageInput] | Unset = UNSET
    key: None | RegistryKeyStatusInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.registry_key_status_input import RegistryKeyStatusInput  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        url = self.url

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

        key_state: str | Unset = UNSET
        if not isinstance(self.key_state, Unset):
            key_state = self.key_state.value

        key_suspect_reason: None | str | Unset
        if isinstance(self.key_suspect_reason, Unset):
            key_suspect_reason = UNSET
        else:
            key_suspect_reason = self.key_suspect_reason

        brokered = self.brokered

        enabled = self.enabled

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        packages: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.packages, Unset):
            packages = []
            for packages_item_data in self.packages:
                packages_item = packages_item_data.to_dict()
                packages.append(packages_item)

        key: dict[str, Any] | None | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        elif isinstance(self.key, RegistryKeyStatusInput):
            key = self.key.to_dict()
        else:
            key = self.key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if name is not UNSET:
            field_dict["Name"] = name
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if url is not UNSET:
            field_dict["Url"] = url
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
        if key_state is not UNSET:
            field_dict["KeyState"] = key_state
        if key_suspect_reason is not UNSET:
            field_dict["KeySuspectReason"] = key_suspect_reason
        if brokered is not UNSET:
            field_dict["Brokered"] = brokered
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc
        if packages is not UNSET:
            field_dict["Packages"] = packages
        if key is not UNSET:
            field_dict["Key"] = key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.registry_key_status_input import RegistryKeyStatusInput  # noqa: PLC0415
        from ..models.registry_package_input import RegistryPackageInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        tenant_id = d.pop("TenantId", UNSET)

        name = d.pop("Name", UNSET)

        _kind = d.pop("Kind", UNSET)
        kind: RegistryKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = RegistryKindEnum(_kind)

        url = d.pop("Url", UNSET)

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

        _key_state = d.pop("KeyState", UNSET)
        key_state: RegistryKeyStateEnum | Unset
        if isinstance(_key_state, Unset):
            key_state = UNSET
        else:
            key_state = RegistryKeyStateEnum(_key_state)

        def _parse_key_suspect_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_suspect_reason = _parse_key_suspect_reason(d.pop("KeySuspectReason", UNSET))

        brokered = d.pop("Brokered", UNSET)

        enabled = d.pop("Enabled", UNSET)

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        _packages = d.pop("Packages", UNSET)
        packages: list[RegistryPackageInput] | Unset = UNSET
        if _packages is not UNSET:
            packages = []
            for packages_item_data in _packages:
                packages_item = RegistryPackageInput.from_dict(packages_item_data)

                packages.append(packages_item)

        def _parse_key(data: object) -> None | RegistryKeyStatusInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                key_type_0 = RegistryKeyStatusInput.from_dict(data)

                return key_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RegistryKeyStatusInput | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        package_registry_input = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            kind=kind,
            url=url,
            publish_url=publish_url,
            key_page_url=key_page_url,
            secret_id=secret_id,
            key_reach=key_reach,
            key_issued_utc=key_issued_utc,
            key_expires_utc=key_expires_utc,
            key_state=key_state,
            key_suspect_reason=key_suspect_reason,
            brokered=brokered,
            enabled=enabled,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            packages=packages,
            key=key,
        )

        package_registry_input.additional_properties = d
        return package_registry_input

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
