from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_note_author_kind_enum import BlackBoxNoteAuthorKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxNoteAddRequest")

_WIRE_NAMES = camel_names(
    "Body",
    "AuthorKind",
)


@_attrs_define
class BlackBoxNoteAddRequest:
    """
    Attributes:
        body (str | Unset):
        author_kind (BlackBoxNoteAuthorKindEnum | None | Unset):
    """

    body: str | Unset = UNSET
    author_kind: BlackBoxNoteAuthorKindEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        body = self.body

        author_kind: None | str | Unset
        if isinstance(self.author_kind, Unset):
            author_kind = UNSET
        elif isinstance(self.author_kind, BlackBoxNoteAuthorKindEnum):
            author_kind = self.author_kind.value
        else:
            author_kind = self.author_kind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if body is not UNSET:
            field_dict["Body"] = body
        if author_kind is not UNSET:
            field_dict["AuthorKind"] = author_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        body = d.pop("Body", UNSET)

        def _parse_author_kind(data: object) -> BlackBoxNoteAuthorKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                author_kind_type_0 = BlackBoxNoteAuthorKindEnum(data)

                return author_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxNoteAuthorKindEnum | None | Unset, data)

        author_kind = _parse_author_kind(d.pop("AuthorKind", UNSET))

        black_box_note_add_request = cls(
            body=body,
            author_kind=author_kind,
        )

        black_box_note_add_request.additional_properties = d
        return black_box_note_add_request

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
