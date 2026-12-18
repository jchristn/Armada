from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_kind_enum import SecretKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.secret_reveal_scope import SecretRevealScope


T = TypeVar("T", bound="Secret")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Kind",
    "HasValue",
    "Location",
    "CreatedUtc",
    "LastUpdateUtc",
    "Description",
    "ValuePreview",
    "CreatedByUserId",
    "ValueSetByUserId",
    "ValueSetUtc",
    "LastRevealedUtc",
    "RevealScopes",
)


@_attrs_define
class Secret:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        kind (SecretKindEnum):
        has_value (bool):
        location (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        description (None | str | Unset):
        value_preview (None | str | Unset):
        created_by_user_id (None | str | Unset):
        value_set_by_user_id (None | str | Unset):
        value_set_utc (datetime.datetime | None | Unset):
        last_revealed_utc (datetime.datetime | None | Unset):
        reveal_scopes (list[SecretRevealScope] | None | Unset):
    """

    id: str
    tenant_id: str
    name: str
    kind: SecretKindEnum
    has_value: bool
    location: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    description: None | str | Unset = UNSET
    value_preview: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    value_set_by_user_id: None | str | Unset = UNSET
    value_set_utc: datetime.datetime | None | Unset = UNSET
    last_revealed_utc: datetime.datetime | None | Unset = UNSET
    reveal_scopes: list[SecretRevealScope] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        kind = self.kind.value

        has_value = self.has_value

        location = self.location

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        value_preview: None | str | Unset
        if isinstance(self.value_preview, Unset):
            value_preview = UNSET
        else:
            value_preview = self.value_preview

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        value_set_by_user_id: None | str | Unset
        if isinstance(self.value_set_by_user_id, Unset):
            value_set_by_user_id = UNSET
        else:
            value_set_by_user_id = self.value_set_by_user_id

        value_set_utc: None | str | Unset
        if isinstance(self.value_set_utc, Unset):
            value_set_utc = UNSET
        elif isinstance(self.value_set_utc, datetime.datetime):
            value_set_utc = utc_text(self.value_set_utc)
        else:
            value_set_utc = self.value_set_utc

        last_revealed_utc: None | str | Unset
        if isinstance(self.last_revealed_utc, Unset):
            last_revealed_utc = UNSET
        elif isinstance(self.last_revealed_utc, datetime.datetime):
            last_revealed_utc = utc_text(self.last_revealed_utc)
        else:
            last_revealed_utc = self.last_revealed_utc

        reveal_scopes: list[dict[str, Any]] | None | Unset
        if isinstance(self.reveal_scopes, Unset):
            reveal_scopes = UNSET
        elif isinstance(self.reveal_scopes, list):
            reveal_scopes = []
            for reveal_scopes_type_0_item_data in self.reveal_scopes:
                reveal_scopes_type_0_item = reveal_scopes_type_0_item_data.to_dict()
                reveal_scopes.append(reveal_scopes_type_0_item)

        else:
            reveal_scopes = self.reveal_scopes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Kind": kind,
                "HasValue": has_value,
                "Location": location,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if value_preview is not UNSET:
            field_dict["ValuePreview"] = value_preview
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if value_set_by_user_id is not UNSET:
            field_dict["ValueSetByUserId"] = value_set_by_user_id
        if value_set_utc is not UNSET:
            field_dict["ValueSetUtc"] = value_set_utc
        if last_revealed_utc is not UNSET:
            field_dict["LastRevealedUtc"] = last_revealed_utc
        if reveal_scopes is not UNSET:
            field_dict["RevealScopes"] = reveal_scopes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.secret_reveal_scope import SecretRevealScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        kind = SecretKindEnum(d.pop("Kind"))

        has_value = d.pop("HasValue")

        location = d.pop("Location")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_value_preview(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        value_preview = _parse_value_preview(d.pop("ValuePreview", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_value_set_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        value_set_by_user_id = _parse_value_set_by_user_id(d.pop("ValueSetByUserId", UNSET))

        def _parse_value_set_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                value_set_utc_type_0 = datetime.datetime.fromisoformat(data)

                return value_set_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        value_set_utc = _parse_value_set_utc(d.pop("ValueSetUtc", UNSET))

        def _parse_last_revealed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_revealed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_revealed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_revealed_utc = _parse_last_revealed_utc(d.pop("LastRevealedUtc", UNSET))

        def _parse_reveal_scopes(data: object) -> list[SecretRevealScope] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                reveal_scopes_type_0 = []
                _reveal_scopes_type_0 = data
                for reveal_scopes_type_0_item_data in _reveal_scopes_type_0:
                    reveal_scopes_type_0_item = SecretRevealScope.from_dict(reveal_scopes_type_0_item_data)

                    reveal_scopes_type_0.append(reveal_scopes_type_0_item)

                return reveal_scopes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[SecretRevealScope] | None | Unset, data)

        reveal_scopes = _parse_reveal_scopes(d.pop("RevealScopes", UNSET))

        secret = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            kind=kind,
            has_value=has_value,
            location=location,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            description=description,
            value_preview=value_preview,
            created_by_user_id=created_by_user_id,
            value_set_by_user_id=value_set_by_user_id,
            value_set_utc=value_set_utc,
            last_revealed_utc=last_revealed_utc,
            reveal_scopes=reveal_scopes,
        )

        secret.additional_properties = d
        return secret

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
