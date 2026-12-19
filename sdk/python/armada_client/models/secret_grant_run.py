from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.secret_withheld_enum import SecretWithheldEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SecretGrantRun")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "Status",
    "VesselId",
    "VesselName",
    "Duty",
    "Withheld",
    "Message",
)


@_attrs_define
class SecretGrantRun:
    """
    Attributes:
        mission_id (str):
        title (str):
        status (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        duty (DutyEnum | None | Unset):
        withheld (None | SecretWithheldEnum | Unset):
        message (None | str | Unset):
    """

    mission_id: str
    title: str
    status: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    withheld: None | SecretWithheldEnum | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        title = self.title

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        withheld: None | str | Unset
        if isinstance(self.withheld, Unset):
            withheld = UNSET
        elif isinstance(self.withheld, SecretWithheldEnum):
            withheld = self.withheld.value
        else:
            withheld = self.withheld

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
            }
        )
        if status is not UNSET:
            field_dict["Status"] = status
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if withheld is not UNSET:
            field_dict["Withheld"] = withheld
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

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

        def _parse_withheld(data: object) -> None | SecretWithheldEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                withheld_type_0 = SecretWithheldEnum(data)

                return withheld_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SecretWithheldEnum | Unset, data)

        withheld = _parse_withheld(d.pop("Withheld", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        secret_grant_run = cls(
            mission_id=mission_id,
            title=title,
            status=status,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            duty=duty,
            withheld=withheld,
            message=message,
        )

        secret_grant_run.additional_properties = d
        return secret_grant_run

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
