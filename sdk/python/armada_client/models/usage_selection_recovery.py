from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsageSelectionRecovery")

_WIRE_NAMES = camel_names(
    "Id",
    "MissionId",
    "ActorUserId",
    "Reason",
    "AllowFallback",
    "ReserveException",
    "Revision",
    "CreatedUtc",
)


@_attrs_define
class UsageSelectionRecovery:
    """
    Attributes:
        id (str):
        mission_id (str):
        actor_user_id (str):
        reason (str):
        allow_fallback (bool):
        reserve_exception (bool):
        revision (int):
        created_utc (datetime.datetime):
    """

    id: str
    mission_id: str
    actor_user_id: str
    reason: str
    allow_fallback: bool
    reserve_exception: bool
    revision: int
    created_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        mission_id = self.mission_id

        actor_user_id = self.actor_user_id

        reason = self.reason

        allow_fallback = self.allow_fallback

        reserve_exception = self.reserve_exception

        revision = self.revision

        created_utc = utc_text(self.created_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "MissionId": mission_id,
                "ActorUserId": actor_user_id,
                "Reason": reason,
                "AllowFallback": allow_fallback,
                "ReserveException": reserve_exception,
                "Revision": revision,
                "CreatedUtc": created_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        mission_id = d.pop("MissionId")

        actor_user_id = d.pop("ActorUserId")

        reason = d.pop("Reason")

        allow_fallback = d.pop("AllowFallback")

        reserve_exception = d.pop("ReserveException")

        revision = d.pop("Revision")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        usage_selection_recovery = cls(
            id=id,
            mission_id=mission_id,
            actor_user_id=actor_user_id,
            reason=reason,
            allow_fallback=allow_fallback,
            reserve_exception=reserve_exception,
            revision=revision,
            created_utc=created_utc,
        )

        usage_selection_recovery.additional_properties = d
        return usage_selection_recovery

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
