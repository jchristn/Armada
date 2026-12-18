from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_act_kind_enum import GuardActKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GuardAct")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "Title",
    "CreatedUtc",
    "EmployeeId",
    "Hop",
)


@_attrs_define
class GuardAct:
    """
    Attributes:
        kind (GuardActKindEnum):
        id (str):
        title (str):
        created_utc (datetime.datetime):
        employee_id (None | str | Unset):
        hop (int | None | Unset):
    """

    kind: GuardActKindEnum
    id: str
    title: str
    created_utc: datetime.datetime
    employee_id: None | str | Unset = UNSET
    hop: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        id = self.id

        title = self.title

        created_utc = utc_text(self.created_utc)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        hop: int | None | Unset
        if isinstance(self.hop, Unset):
            hop = UNSET
        else:
            hop = self.hop

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "Title": title,
                "CreatedUtc": created_utc,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if hop is not UNSET:
            field_dict["Hop"] = hop

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = GuardActKindEnum(d.pop("Kind"))

        id = d.pop("Id")

        title = d.pop("Title")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_hop(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        hop = _parse_hop(d.pop("Hop", UNSET))

        guard_act = cls(
            kind=kind,
            id=id,
            title=title,
            created_utc=created_utc,
            employee_id=employee_id,
            hop=hop,
        )

        guard_act.additional_properties = d
        return guard_act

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
