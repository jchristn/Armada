from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="TeamConnectionRequest")

_WIRE_NAMES = camel_names(
    "FirstEmployeeId",
    "SecondEmployeeId",
    "Reason",
)


@_attrs_define
class TeamConnectionRequest:
    """
    Attributes:
        first_employee_id (None | str | Unset):
        second_employee_id (None | str | Unset):
        reason (None | str | Unset):
    """

    first_employee_id: None | str | Unset = UNSET
    second_employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        first_employee_id: None | str | Unset
        if isinstance(self.first_employee_id, Unset):
            first_employee_id = UNSET
        else:
            first_employee_id = self.first_employee_id

        second_employee_id: None | str | Unset
        if isinstance(self.second_employee_id, Unset):
            second_employee_id = UNSET
        else:
            second_employee_id = self.second_employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if first_employee_id is not UNSET:
            field_dict["FirstEmployeeId"] = first_employee_id
        if second_employee_id is not UNSET:
            field_dict["SecondEmployeeId"] = second_employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_first_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_employee_id = _parse_first_employee_id(d.pop("FirstEmployeeId", UNSET))

        def _parse_second_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        second_employee_id = _parse_second_employee_id(d.pop("SecondEmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        team_connection_request = cls(
            first_employee_id=first_employee_id,
            second_employee_id=second_employee_id,
            reason=reason,
        )

        team_connection_request.additional_properties = d
        return team_connection_request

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
