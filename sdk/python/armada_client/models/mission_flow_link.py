from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.mission_flow_link_kind_enum import MissionFlowLinkKindEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MissionFlowLink")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Kind",
    "StageMissionId",
    "Title",
    "Status",
    "EmployeeName",
    "Duty",
)


@_attrs_define
class MissionFlowLink:
    """
    Attributes:
        mission_id (str):
        kind (MissionFlowLinkKindEnum):
        stage_mission_id (str):
        title (str):
        status (MissionStatusEnum):
        employee_name (None | str | Unset):
        duty (DutyEnum | None | Unset):
    """

    mission_id: str
    kind: MissionFlowLinkKindEnum
    stage_mission_id: str
    title: str
    status: MissionStatusEnum
    employee_name: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        kind = self.kind.value

        stage_mission_id = self.stage_mission_id

        title = self.title

        status = self.status.value

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Kind": kind,
                "StageMissionId": stage_mission_id,
                "Title": title,
                "Status": status,
            }
        )
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if duty is not UNSET:
            field_dict["Duty"] = duty

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        kind = MissionFlowLinkKindEnum(d.pop("Kind"))

        stage_mission_id = d.pop("StageMissionId")

        title = d.pop("Title")

        status = MissionStatusEnum(d.pop("Status"))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        mission_flow_link = cls(
            mission_id=mission_id,
            kind=kind,
            stage_mission_id=stage_mission_id,
            title=title,
            status=status,
            employee_name=employee_name,
            duty=duty,
        )

        mission_flow_link.additional_properties = d
        return mission_flow_link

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
