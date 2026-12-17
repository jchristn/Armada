from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mission_attempt import MissionAttempt


T = TypeVar("T", bound="MissionAttemptHistory")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Mode",
    "Status",
    "TierUpCount",
    "ReworkTieredUp",
    "RedispatchAttempts",
    "OutputRepairAttempts",
    "NoOpRedispatchAttempts",
    "StallRecoveryAttempts",
    "ModelTimeoutRecoveries",
    "ProcessExitRecoveries",
    "AdmiralRestartRecoveries",
    "HostLostRecoveries",
    "Attempts",
    "VoyageId",
    "EmployeeName",
    "CaptainId",
    "Tier",
    "TieredUpFromCaptainId",
    "TieredUpFromModel",
)


@_attrs_define
class MissionAttemptHistory:
    """
    Attributes:
        mission_id (str):
        mode (MissionModeEnum):
        status (MissionStatusEnum):
        tier_up_count (int):
        rework_tiered_up (bool):
        redispatch_attempts (int):
        output_repair_attempts (int):
        no_op_redispatch_attempts (int):
        stall_recovery_attempts (int):
        model_timeout_recoveries (int):
        process_exit_recoveries (int):
        admiral_restart_recoveries (int):
        host_lost_recoveries (int):
        attempts (list[MissionAttempt]):
        voyage_id (None | str | Unset):
        employee_name (None | str | Unset):
        captain_id (None | str | Unset):
        tier (CaptainTierEnum | None | Unset):
        tiered_up_from_captain_id (None | str | Unset):
        tiered_up_from_model (None | str | Unset):
    """

    mission_id: str
    mode: MissionModeEnum
    status: MissionStatusEnum
    tier_up_count: int
    rework_tiered_up: bool
    redispatch_attempts: int
    output_repair_attempts: int
    no_op_redispatch_attempts: int
    stall_recovery_attempts: int
    model_timeout_recoveries: int
    process_exit_recoveries: int
    admiral_restart_recoveries: int
    host_lost_recoveries: int
    attempts: list[MissionAttempt]
    voyage_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    tiered_up_from_captain_id: None | str | Unset = UNSET
    tiered_up_from_model: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mission_id = self.mission_id

        mode = self.mode.value

        status = self.status.value

        tier_up_count = self.tier_up_count

        rework_tiered_up = self.rework_tiered_up

        redispatch_attempts = self.redispatch_attempts

        output_repair_attempts = self.output_repair_attempts

        no_op_redispatch_attempts = self.no_op_redispatch_attempts

        stall_recovery_attempts = self.stall_recovery_attempts

        model_timeout_recoveries = self.model_timeout_recoveries

        process_exit_recoveries = self.process_exit_recoveries

        admiral_restart_recoveries = self.admiral_restart_recoveries

        host_lost_recoveries = self.host_lost_recoveries

        attempts = []
        for attempts_item_data in self.attempts:
            attempts_item = attempts_item_data.to_dict()
            attempts.append(attempts_item)

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        tiered_up_from_captain_id: None | str | Unset
        if isinstance(self.tiered_up_from_captain_id, Unset):
            tiered_up_from_captain_id = UNSET
        else:
            tiered_up_from_captain_id = self.tiered_up_from_captain_id

        tiered_up_from_model: None | str | Unset
        if isinstance(self.tiered_up_from_model, Unset):
            tiered_up_from_model = UNSET
        else:
            tiered_up_from_model = self.tiered_up_from_model

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Mode": mode,
                "Status": status,
                "TierUpCount": tier_up_count,
                "ReworkTieredUp": rework_tiered_up,
                "RedispatchAttempts": redispatch_attempts,
                "OutputRepairAttempts": output_repair_attempts,
                "NoOpRedispatchAttempts": no_op_redispatch_attempts,
                "StallRecoveryAttempts": stall_recovery_attempts,
                "ModelTimeoutRecoveries": model_timeout_recoveries,
                "ProcessExitRecoveries": process_exit_recoveries,
                "AdmiralRestartRecoveries": admiral_restart_recoveries,
                "HostLostRecoveries": host_lost_recoveries,
                "Attempts": attempts,
            }
        )
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if tiered_up_from_captain_id is not UNSET:
            field_dict["TieredUpFromCaptainId"] = tiered_up_from_captain_id
        if tiered_up_from_model is not UNSET:
            field_dict["TieredUpFromModel"] = tiered_up_from_model

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_attempt import MissionAttempt  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        mode = MissionModeEnum(d.pop("Mode"))

        status = MissionStatusEnum(d.pop("Status"))

        tier_up_count = d.pop("TierUpCount")

        rework_tiered_up = d.pop("ReworkTieredUp")

        redispatch_attempts = d.pop("RedispatchAttempts")

        output_repair_attempts = d.pop("OutputRepairAttempts")

        no_op_redispatch_attempts = d.pop("NoOpRedispatchAttempts")

        stall_recovery_attempts = d.pop("StallRecoveryAttempts")

        model_timeout_recoveries = d.pop("ModelTimeoutRecoveries")

        process_exit_recoveries = d.pop("ProcessExitRecoveries")

        admiral_restart_recoveries = d.pop("AdmiralRestartRecoveries")

        host_lost_recoveries = d.pop("HostLostRecoveries")

        attempts = []
        _attempts = d.pop("Attempts")
        for attempts_item_data in _attempts:
            attempts_item = MissionAttempt.from_dict(attempts_item_data)

            attempts.append(attempts_item)

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_tiered_up_from_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_captain_id = _parse_tiered_up_from_captain_id(d.pop("TieredUpFromCaptainId", UNSET))

        def _parse_tiered_up_from_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_model = _parse_tiered_up_from_model(d.pop("TieredUpFromModel", UNSET))

        mission_attempt_history = cls(
            mission_id=mission_id,
            mode=mode,
            status=status,
            tier_up_count=tier_up_count,
            rework_tiered_up=rework_tiered_up,
            redispatch_attempts=redispatch_attempts,
            output_repair_attempts=output_repair_attempts,
            no_op_redispatch_attempts=no_op_redispatch_attempts,
            stall_recovery_attempts=stall_recovery_attempts,
            model_timeout_recoveries=model_timeout_recoveries,
            process_exit_recoveries=process_exit_recoveries,
            admiral_restart_recoveries=admiral_restart_recoveries,
            host_lost_recoveries=host_lost_recoveries,
            attempts=attempts,
            voyage_id=voyage_id,
            employee_name=employee_name,
            captain_id=captain_id,
            tier=tier,
            tiered_up_from_captain_id=tiered_up_from_captain_id,
            tiered_up_from_model=tiered_up_from_model,
        )

        mission_attempt_history.additional_properties = d
        return mission_attempt_history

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
