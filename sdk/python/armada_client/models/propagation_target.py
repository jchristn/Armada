from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.propagation_hold_reason_enum import PropagationHoldReasonEnum
from ..models.propagation_target_state_enum import PropagationTargetStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="PropagationTarget")

_WIRE_NAMES = camel_names(
    "PropagationId",
    "TenantId",
    "VesselId",
    "VesselName",
    "Position",
    "Batch",
    "State",
    "Uses",
    "CreatedUtc",
    "LastUpdateUtc",
    "HoldReason",
    "Message",
    "LineageId",
    "FleetActionRunId",
    "VoyageId",
    "CompletedUtc",
)


@_attrs_define
class PropagationTarget:
    """
    Attributes:
        propagation_id (str):
        tenant_id (str):
        vessel_id (str):
        vessel_name (str):
        position (int):
        batch (int):
        state (PropagationTargetStateEnum):
        uses (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        hold_reason (None | PropagationHoldReasonEnum | Unset):
        message (None | str | Unset):
        lineage_id (None | str | Unset):
        fleet_action_run_id (None | str | Unset):
        voyage_id (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    propagation_id: str
    tenant_id: str
    vessel_id: str
    vessel_name: str
    position: int
    batch: int
    state: PropagationTargetStateEnum
    uses: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    hold_reason: None | PropagationHoldReasonEnum | Unset = UNSET
    message: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    fleet_action_run_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        propagation_id = self.propagation_id

        tenant_id = self.tenant_id

        vessel_id = self.vessel_id

        vessel_name = self.vessel_name

        position = self.position

        batch = self.batch

        state = self.state.value

        uses = self.uses

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        hold_reason: None | str | Unset
        if isinstance(self.hold_reason, Unset):
            hold_reason = UNSET
        elif isinstance(self.hold_reason, PropagationHoldReasonEnum):
            hold_reason = self.hold_reason.value
        else:
            hold_reason = self.hold_reason

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        fleet_action_run_id: None | str | Unset
        if isinstance(self.fleet_action_run_id, Unset):
            fleet_action_run_id = UNSET
        else:
            fleet_action_run_id = self.fleet_action_run_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PropagationId": propagation_id,
                "TenantId": tenant_id,
                "VesselId": vessel_id,
                "VesselName": vessel_name,
                "Position": position,
                "Batch": batch,
                "State": state,
                "Uses": uses,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if hold_reason is not UNSET:
            field_dict["HoldReason"] = hold_reason
        if message is not UNSET:
            field_dict["Message"] = message
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if fleet_action_run_id is not UNSET:
            field_dict["FleetActionRunId"] = fleet_action_run_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        propagation_id = d.pop("PropagationId")

        tenant_id = d.pop("TenantId")

        vessel_id = d.pop("VesselId")

        vessel_name = d.pop("VesselName")

        position = d.pop("Position")

        batch = d.pop("Batch")

        state = PropagationTargetStateEnum(d.pop("State"))

        uses = d.pop("Uses")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_hold_reason(data: object) -> None | PropagationHoldReasonEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                hold_reason_type_0 = PropagationHoldReasonEnum(data)

                return hold_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PropagationHoldReasonEnum | Unset, data)

        hold_reason = _parse_hold_reason(d.pop("HoldReason", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_fleet_action_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_action_run_id = _parse_fleet_action_run_id(d.pop("FleetActionRunId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        propagation_target = cls(
            propagation_id=propagation_id,
            tenant_id=tenant_id,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            position=position,
            batch=batch,
            state=state,
            uses=uses,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            hold_reason=hold_reason,
            message=message,
            lineage_id=lineage_id,
            fleet_action_run_id=fleet_action_run_id,
            voyage_id=voyage_id,
            completed_utc=completed_utc,
        )

        propagation_target.additional_properties = d
        return propagation_target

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
