from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_note_author_kind_enum import BlackBoxNoteAuthorKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxNote")

_WIRE_NAMES = camel_names(
    "Id",
    "EntryId",
    "AuthorKind",
    "Body",
    "CreatedUtc",
    "TenantId",
    "UserId",
)


@_attrs_define
class BlackBoxNote:
    """
    Attributes:
        id (str):
        entry_id (str):
        author_kind (BlackBoxNoteAuthorKindEnum):
        body (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
    """

    id: str
    entry_id: str
    author_kind: BlackBoxNoteAuthorKindEnum
    body: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        entry_id = self.entry_id

        author_kind = self.author_kind.value

        body = self.body

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "EntryId": entry_id,
                "AuthorKind": author_kind,
                "Body": body,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        entry_id = d.pop("EntryId")

        author_kind = BlackBoxNoteAuthorKindEnum(d.pop("AuthorKind"))

        body = d.pop("Body")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        black_box_note = cls(
            id=id,
            entry_id=entry_id,
            author_kind=author_kind,
            body=body,
            created_utc=created_utc,
            tenant_id=tenant_id,
            user_id=user_id,
        )

        black_box_note.additional_properties = d
        return black_box_note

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
