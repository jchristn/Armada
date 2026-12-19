from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="SecretValueChange")

_WIRE_NAMES = camel_names(
    "ChangeNumber",
    "SetUtc",
    "SetByUserId",
    "HarborId",
)


@_attrs_define
class SecretValueChange:
    """
    Attributes:
        change_number (int):
        set_utc (datetime.datetime):
        set_by_user_id (None | str | Unset):
        harbor_id (None | str | Unset):
    """

    change_number: int
    set_utc: datetime.datetime
    set_by_user_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        change_number = self.change_number

        set_utc = utc_text(self.set_utc)

        set_by_user_id: None | str | Unset
        if isinstance(self.set_by_user_id, Unset):
            set_by_user_id = UNSET
        else:
            set_by_user_id = self.set_by_user_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ChangeNumber": change_number,
                "SetUtc": set_utc,
            }
        )
        if set_by_user_id is not UNSET:
            field_dict["SetByUserId"] = set_by_user_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        change_number = d.pop("ChangeNumber")

        set_utc = datetime.datetime.fromisoformat(d.pop("SetUtc"))

        def _parse_set_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        set_by_user_id = _parse_set_by_user_id(d.pop("SetByUserId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        secret_value_change = cls(
            change_number=change_number,
            set_utc=set_utc,
            set_by_user_id=set_by_user_id,
            harbor_id=harbor_id,
        )

        secret_value_change.additional_properties = d
        return secret_value_change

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
