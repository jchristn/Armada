from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="DeskEntry")

_WIRE_NAMES = camel_names(
    "Id",
    "Text",
    "State",
    "By",
    "Utc",
)


@_attrs_define
class DeskEntry:
    """
    Attributes:
        id (str):
        text (str):
        state (None | str | Unset):
        by (None | str | Unset):
        utc (datetime.datetime | None | Unset):
    """

    id: str
    text: str
    state: None | str | Unset = UNSET
    by: None | str | Unset = UNSET
    utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        text = self.text

        state: None | str | Unset
        if isinstance(self.state, Unset):
            state = UNSET
        else:
            state = self.state

        by: None | str | Unset
        if isinstance(self.by, Unset):
            by = UNSET
        else:
            by = self.by

        utc: None | str | Unset
        if isinstance(self.utc, Unset):
            utc = UNSET
        elif isinstance(self.utc, datetime.datetime):
            utc = utc_text(self.utc)
        else:
            utc = self.utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Text": text,
            }
        )
        if state is not UNSET:
            field_dict["State"] = state
        if by is not UNSET:
            field_dict["By"] = by
        if utc is not UNSET:
            field_dict["Utc"] = utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        text = d.pop("Text")

        def _parse_state(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        state = _parse_state(d.pop("State", UNSET))

        def _parse_by(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        by = _parse_by(d.pop("By", UNSET))

        def _parse_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                utc_type_0 = datetime.datetime.fromisoformat(data)

                return utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        utc = _parse_utc(d.pop("Utc", UNSET))

        desk_entry = cls(
            id=id,
            text=text,
            state=state,
            by=by,
            utc=utc,
        )

        desk_entry.additional_properties = d
        return desk_entry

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
