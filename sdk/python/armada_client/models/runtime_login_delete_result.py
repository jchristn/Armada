from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginDeleteResult")

_WIRE_NAMES = camel_names(
    "LoginId",
    "CaptainIds",
    "ReplacementLoginId",
)


@_attrs_define
class RuntimeLoginDeleteResult:
    """
    Attributes:
        login_id (str):
        captain_ids (list[str]):
        replacement_login_id (None | str | Unset):
    """

    login_id: str
    captain_ids: list[str]
    replacement_login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        captain_ids = self.captain_ids

        replacement_login_id: None | str | Unset
        if isinstance(self.replacement_login_id, Unset):
            replacement_login_id = UNSET
        else:
            replacement_login_id = self.replacement_login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "CaptainIds": captain_ids,
            }
        )
        if replacement_login_id is not UNSET:
            field_dict["ReplacementLoginId"] = replacement_login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        captain_ids = cast(list[str], d.pop("CaptainIds"))

        def _parse_replacement_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        replacement_login_id = _parse_replacement_login_id(d.pop("ReplacementLoginId", UNSET))

        runtime_login_delete_result = cls(
            login_id=login_id,
            captain_ids=captain_ids,
            replacement_login_id=replacement_login_id,
        )

        runtime_login_delete_result.additional_properties = d
        return runtime_login_delete_result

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
