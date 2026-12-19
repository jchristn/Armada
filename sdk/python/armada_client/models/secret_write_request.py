from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_kind_enum import SecretKindEnum
from ..models.secret_provider_enum import SecretProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.secret_lease_options_input import SecretLeaseOptionsInput


T = TypeVar("T", bound="SecretWriteRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Kind",
    "Description",
    "Value",
    "Provider",
    "HarborId",
    "ReferenceKey",
    "ReferenceField",
    "Lease",
    "ExpiresUtc",
    "RemoveExpiry",
)


@_attrs_define
class SecretWriteRequest:
    """
    Attributes:
        name (None | str | Unset):
        kind (None | SecretKindEnum | Unset):
        description (None | str | Unset):
        value (None | str | Unset):
        provider (None | SecretProviderEnum | Unset):
        harbor_id (None | str | Unset):
        reference_key (None | str | Unset):
        reference_field (None | str | Unset):
        lease (None | SecretLeaseOptionsInput | Unset):
        expires_utc (datetime.datetime | None | Unset):
        remove_expiry (bool | Unset):
    """

    name: None | str | Unset = UNSET
    kind: None | SecretKindEnum | Unset = UNSET
    description: None | str | Unset = UNSET
    value: None | str | Unset = UNSET
    provider: None | SecretProviderEnum | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    reference_key: None | str | Unset = UNSET
    reference_field: None | str | Unset = UNSET
    lease: None | SecretLeaseOptionsInput | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    remove_expiry: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.secret_lease_options_input import SecretLeaseOptionsInput  # noqa: PLC0415

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, SecretKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        value: None | str | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        elif isinstance(self.provider, SecretProviderEnum):
            provider = self.provider.value
        else:
            provider = self.provider

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        reference_key: None | str | Unset
        if isinstance(self.reference_key, Unset):
            reference_key = UNSET
        else:
            reference_key = self.reference_key

        reference_field: None | str | Unset
        if isinstance(self.reference_field, Unset):
            reference_field = UNSET
        else:
            reference_field = self.reference_field

        lease: dict[str, Any] | None | Unset
        if isinstance(self.lease, Unset):
            lease = UNSET
        elif isinstance(self.lease, SecretLeaseOptionsInput):
            lease = self.lease.to_dict()
        else:
            lease = self.lease

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        remove_expiry = self.remove_expiry

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if description is not UNSET:
            field_dict["Description"] = description
        if value is not UNSET:
            field_dict["Value"] = value
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if reference_key is not UNSET:
            field_dict["ReferenceKey"] = reference_key
        if reference_field is not UNSET:
            field_dict["ReferenceField"] = reference_field
        if lease is not UNSET:
            field_dict["Lease"] = lease
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if remove_expiry is not UNSET:
            field_dict["RemoveExpiry"] = remove_expiry

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.secret_lease_options_input import SecretLeaseOptionsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_kind(data: object) -> None | SecretKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = SecretKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SecretKindEnum | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_provider(data: object) -> None | SecretProviderEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                provider_type_0 = SecretProviderEnum(data)

                return provider_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SecretProviderEnum | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_reference_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reference_key = _parse_reference_key(d.pop("ReferenceKey", UNSET))

        def _parse_reference_field(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reference_field = _parse_reference_field(d.pop("ReferenceField", UNSET))

        def _parse_lease(data: object) -> None | SecretLeaseOptionsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                lease_type_0 = SecretLeaseOptionsInput.from_dict(data)

                return lease_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SecretLeaseOptionsInput | Unset, data)

        lease = _parse_lease(d.pop("Lease", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        remove_expiry = d.pop("RemoveExpiry", UNSET)

        secret_write_request = cls(
            name=name,
            kind=kind,
            description=description,
            value=value,
            provider=provider,
            harbor_id=harbor_id,
            reference_key=reference_key,
            reference_field=reference_field,
            lease=lease,
            expires_utc=expires_utc,
            remove_expiry=remove_expiry,
        )

        secret_write_request.additional_properties = d
        return secret_write_request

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
