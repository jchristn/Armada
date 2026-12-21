from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lineage_root_kind_enum import LineageRootKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionFlowRequest")

_WIRE_NAMES = camel_names(
    "BriefLength",
    "CreatedUtc",
    "RootKind",
    "EmployeeId",
    "EmployeeName",
    "UserId",
    "UserName",
    "LineageId",
    "Brief",
)


@_attrs_define
class MissionFlowRequest:
    """
    Attributes:
        brief_length (int):
        created_utc (datetime.datetime):
        root_kind (LineageRootKindEnum | None | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        user_id (None | str | Unset):
        user_name (None | str | Unset):
        lineage_id (None | str | Unset):
        brief (None | str | Unset):
    """

    brief_length: int
    created_utc: datetime.datetime
    root_kind: LineageRootKindEnum | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    user_name: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    brief: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        brief_length = self.brief_length

        created_utc = utc_text(self.created_utc)

        root_kind: None | str | Unset
        if isinstance(self.root_kind, Unset):
            root_kind = UNSET
        elif isinstance(self.root_kind, LineageRootKindEnum):
            root_kind = self.root_kind.value
        else:
            root_kind = self.root_kind

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        user_name: None | str | Unset
        if isinstance(self.user_name, Unset):
            user_name = UNSET
        else:
            user_name = self.user_name

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        brief: None | str | Unset
        if isinstance(self.brief, Unset):
            brief = UNSET
        else:
            brief = self.brief

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BriefLength": brief_length,
                "CreatedUtc": created_utc,
            }
        )
        if root_kind is not UNSET:
            field_dict["RootKind"] = root_kind
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if user_name is not UNSET:
            field_dict["UserName"] = user_name
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if brief is not UNSET:
            field_dict["Brief"] = brief

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        brief_length = d.pop("BriefLength")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_root_kind(data: object) -> LineageRootKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                root_kind_type_0 = LineageRootKindEnum(data)

                return root_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LineageRootKindEnum | None | Unset, data)

        root_kind = _parse_root_kind(d.pop("RootKind", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_user_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_name = _parse_user_name(d.pop("UserName", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_brief(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        brief = _parse_brief(d.pop("Brief", UNSET))

        mission_flow_request = cls(
            brief_length=brief_length,
            created_utc=created_utc,
            root_kind=root_kind,
            employee_id=employee_id,
            employee_name=employee_name,
            user_id=user_id,
            user_name=user_name,
            lineage_id=lineage_id,
            brief=brief,
        )

        mission_flow_request.additional_properties = d
        return mission_flow_request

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
