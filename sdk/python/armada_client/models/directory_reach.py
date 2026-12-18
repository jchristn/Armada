from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.directory_line_enum import DirectoryLineEnum
from ..models.directory_reach_enum import DirectoryReachEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="DirectoryReach")

_WIRE_NAMES = camel_names(
    "Kind",
    "Text",
    "Line",
    "ViaEmployeeId",
    "ViaEmployeeName",
    "TeamConnectionId",
)


@_attrs_define
class DirectoryReach:
    """
    Attributes:
        kind (DirectoryReachEnum):
        text (str):
        line (DirectoryLineEnum | None | Unset):
        via_employee_id (None | str | Unset):
        via_employee_name (None | str | Unset):
        team_connection_id (None | str | Unset):
    """

    kind: DirectoryReachEnum
    text: str
    line: DirectoryLineEnum | None | Unset = UNSET
    via_employee_id: None | str | Unset = UNSET
    via_employee_name: None | str | Unset = UNSET
    team_connection_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        text = self.text

        line: None | str | Unset
        if isinstance(self.line, Unset):
            line = UNSET
        elif isinstance(self.line, DirectoryLineEnum):
            line = self.line.value
        else:
            line = self.line

        via_employee_id: None | str | Unset
        if isinstance(self.via_employee_id, Unset):
            via_employee_id = UNSET
        else:
            via_employee_id = self.via_employee_id

        via_employee_name: None | str | Unset
        if isinstance(self.via_employee_name, Unset):
            via_employee_name = UNSET
        else:
            via_employee_name = self.via_employee_name

        team_connection_id: None | str | Unset
        if isinstance(self.team_connection_id, Unset):
            team_connection_id = UNSET
        else:
            team_connection_id = self.team_connection_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Text": text,
            }
        )
        if line is not UNSET:
            field_dict["Line"] = line
        if via_employee_id is not UNSET:
            field_dict["ViaEmployeeId"] = via_employee_id
        if via_employee_name is not UNSET:
            field_dict["ViaEmployeeName"] = via_employee_name
        if team_connection_id is not UNSET:
            field_dict["TeamConnectionId"] = team_connection_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = DirectoryReachEnum(d.pop("Kind"))

        text = d.pop("Text")

        def _parse_line(data: object) -> DirectoryLineEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                line_type_0 = DirectoryLineEnum(data)

                return line_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DirectoryLineEnum | None | Unset, data)

        line = _parse_line(d.pop("Line", UNSET))

        def _parse_via_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        via_employee_id = _parse_via_employee_id(d.pop("ViaEmployeeId", UNSET))

        def _parse_via_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        via_employee_name = _parse_via_employee_name(d.pop("ViaEmployeeName", UNSET))

        def _parse_team_connection_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        team_connection_id = _parse_team_connection_id(d.pop("TeamConnectionId", UNSET))

        directory_reach = cls(
            kind=kind,
            text=text,
            line=line,
            via_employee_id=via_employee_id,
            via_employee_name=via_employee_name,
            team_connection_id=team_connection_id,
        )

        directory_reach.additional_properties = d
        return directory_reach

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
