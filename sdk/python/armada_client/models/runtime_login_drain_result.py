from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RuntimeLoginDrainResult")

_WIRE_NAMES = camel_names(
    "LoginId",
    "Active",
    "RunningMissionIds",
    "RunningMissionCount",
    "Idle",
    "Changed",
    "HoldReasonCode",
    "CheckedUtc",
)


@_attrs_define
class RuntimeLoginDrainResult:
    """
    Attributes:
        login_id (str):
        active (bool):
        running_mission_ids (list[str]):
        running_mission_count (int):
        idle (bool):
        changed (bool):
        hold_reason_code (str):
        checked_utc (datetime.datetime):
    """

    login_id: str
    active: bool
    running_mission_ids: list[str]
    running_mission_count: int
    idle: bool
    changed: bool
    hold_reason_code: str
    checked_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        active = self.active

        running_mission_ids = self.running_mission_ids

        running_mission_count = self.running_mission_count

        idle = self.idle

        changed = self.changed

        hold_reason_code = self.hold_reason_code

        checked_utc = utc_text(self.checked_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "Active": active,
                "RunningMissionIds": running_mission_ids,
                "RunningMissionCount": running_mission_count,
                "Idle": idle,
                "Changed": changed,
                "HoldReasonCode": hold_reason_code,
                "CheckedUtc": checked_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        active = d.pop("Active")

        running_mission_ids = cast(list[str], d.pop("RunningMissionIds"))

        running_mission_count = d.pop("RunningMissionCount")

        idle = d.pop("Idle")

        changed = d.pop("Changed")

        hold_reason_code = d.pop("HoldReasonCode")

        checked_utc = datetime.datetime.fromisoformat(d.pop("CheckedUtc"))

        runtime_login_drain_result = cls(
            login_id=login_id,
            active=active,
            running_mission_ids=running_mission_ids,
            running_mission_count=running_mission_count,
            idle=idle,
            changed=changed,
            hold_reason_code=hold_reason_code,
            checked_utc=checked_utc,
        )

        runtime_login_drain_result.additional_properties = d
        return runtime_login_drain_result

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
