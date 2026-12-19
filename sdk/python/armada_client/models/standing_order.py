from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.standing_order_origin_enum import StandingOrderOriginEnum
from ..models.standing_order_state_enum import StandingOrderStateEnum
from ..models.wake_outcome_enum import WakeOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.standing_order_definition import StandingOrderDefinition


T = TypeVar("T", bound="StandingOrder")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "EmployeeId",
    "Definition",
    "State",
    "Revision",
    "Origin",
    "CurrentIntervalMinutes",
    "ConsecutiveFailures",
    "CreatedUtc",
    "LastUpdateUtc",
    "IsHeld",
    "EmployeeName",
    "RequestedByUserId",
    "CreatedByEmployeeId",
    "NextDueUtc",
    "LastWakeUtc",
    "LastOutcome",
    "LastWakeId",
    "HeldByWakeId",
    "HeldCondition",
    "HeldItemId",
    "PausedReason",
)


@_attrs_define
class StandingOrder:
    """
    Attributes:
        id (str):
        tenant_id (str):
        employee_id (str):
        definition (StandingOrderDefinition):
        state (StandingOrderStateEnum):
        revision (int):
        origin (StandingOrderOriginEnum):
        current_interval_minutes (int):
        consecutive_failures (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        is_held (bool):
        employee_name (None | str | Unset):
        requested_by_user_id (None | str | Unset):
        created_by_employee_id (None | str | Unset):
        next_due_utc (datetime.datetime | None | Unset):
        last_wake_utc (datetime.datetime | None | Unset):
        last_outcome (None | Unset | WakeOutcomeEnum):
        last_wake_id (None | str | Unset):
        held_by_wake_id (None | str | Unset):
        held_condition (None | str | Unset):
        held_item_id (None | str | Unset):
        paused_reason (None | str | Unset):
    """

    id: str
    tenant_id: str
    employee_id: str
    definition: StandingOrderDefinition
    state: StandingOrderStateEnum
    revision: int
    origin: StandingOrderOriginEnum
    current_interval_minutes: int
    consecutive_failures: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    is_held: bool
    employee_name: None | str | Unset = UNSET
    requested_by_user_id: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    next_due_utc: datetime.datetime | None | Unset = UNSET
    last_wake_utc: datetime.datetime | None | Unset = UNSET
    last_outcome: None | Unset | WakeOutcomeEnum = UNSET
    last_wake_id: None | str | Unset = UNSET
    held_by_wake_id: None | str | Unset = UNSET
    held_condition: None | str | Unset = UNSET
    held_item_id: None | str | Unset = UNSET
    paused_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        employee_id = self.employee_id

        definition = self.definition.to_dict()

        state = self.state.value

        revision = self.revision

        origin = self.origin.value

        current_interval_minutes = self.current_interval_minutes

        consecutive_failures = self.consecutive_failures

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        is_held = self.is_held

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        requested_by_user_id: None | str | Unset
        if isinstance(self.requested_by_user_id, Unset):
            requested_by_user_id = UNSET
        else:
            requested_by_user_id = self.requested_by_user_id

        created_by_employee_id: None | str | Unset
        if isinstance(self.created_by_employee_id, Unset):
            created_by_employee_id = UNSET
        else:
            created_by_employee_id = self.created_by_employee_id

        next_due_utc: None | str | Unset
        if isinstance(self.next_due_utc, Unset):
            next_due_utc = UNSET
        elif isinstance(self.next_due_utc, datetime.datetime):
            next_due_utc = utc_text(self.next_due_utc)
        else:
            next_due_utc = self.next_due_utc

        last_wake_utc: None | str | Unset
        if isinstance(self.last_wake_utc, Unset):
            last_wake_utc = UNSET
        elif isinstance(self.last_wake_utc, datetime.datetime):
            last_wake_utc = utc_text(self.last_wake_utc)
        else:
            last_wake_utc = self.last_wake_utc

        last_outcome: None | str | Unset
        if isinstance(self.last_outcome, Unset):
            last_outcome = UNSET
        elif isinstance(self.last_outcome, WakeOutcomeEnum):
            last_outcome = self.last_outcome.value
        else:
            last_outcome = self.last_outcome

        last_wake_id: None | str | Unset
        if isinstance(self.last_wake_id, Unset):
            last_wake_id = UNSET
        else:
            last_wake_id = self.last_wake_id

        held_by_wake_id: None | str | Unset
        if isinstance(self.held_by_wake_id, Unset):
            held_by_wake_id = UNSET
        else:
            held_by_wake_id = self.held_by_wake_id

        held_condition: None | str | Unset
        if isinstance(self.held_condition, Unset):
            held_condition = UNSET
        else:
            held_condition = self.held_condition

        held_item_id: None | str | Unset
        if isinstance(self.held_item_id, Unset):
            held_item_id = UNSET
        else:
            held_item_id = self.held_item_id

        paused_reason: None | str | Unset
        if isinstance(self.paused_reason, Unset):
            paused_reason = UNSET
        else:
            paused_reason = self.paused_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "EmployeeId": employee_id,
                "Definition": definition,
                "State": state,
                "Revision": revision,
                "Origin": origin,
                "CurrentIntervalMinutes": current_interval_minutes,
                "ConsecutiveFailures": consecutive_failures,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "IsHeld": is_held,
            }
        )
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if requested_by_user_id is not UNSET:
            field_dict["RequestedByUserId"] = requested_by_user_id
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id
        if next_due_utc is not UNSET:
            field_dict["NextDueUtc"] = next_due_utc
        if last_wake_utc is not UNSET:
            field_dict["LastWakeUtc"] = last_wake_utc
        if last_outcome is not UNSET:
            field_dict["LastOutcome"] = last_outcome
        if last_wake_id is not UNSET:
            field_dict["LastWakeId"] = last_wake_id
        if held_by_wake_id is not UNSET:
            field_dict["HeldByWakeId"] = held_by_wake_id
        if held_condition is not UNSET:
            field_dict["HeldCondition"] = held_condition
        if held_item_id is not UNSET:
            field_dict["HeldItemId"] = held_item_id
        if paused_reason is not UNSET:
            field_dict["PausedReason"] = paused_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.standing_order_definition import StandingOrderDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        employee_id = d.pop("EmployeeId")

        definition = StandingOrderDefinition.from_dict(d.pop("Definition"))

        state = StandingOrderStateEnum(d.pop("State"))

        revision = d.pop("Revision")

        origin = StandingOrderOriginEnum(d.pop("Origin"))

        current_interval_minutes = d.pop("CurrentIntervalMinutes")

        consecutive_failures = d.pop("ConsecutiveFailures")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        is_held = d.pop("IsHeld")

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_requested_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_user_id = _parse_requested_by_user_id(d.pop("RequestedByUserId", UNSET))

        def _parse_created_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_employee_id = _parse_created_by_employee_id(d.pop("CreatedByEmployeeId", UNSET))

        def _parse_next_due_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_due_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_due_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_due_utc = _parse_next_due_utc(d.pop("NextDueUtc", UNSET))

        def _parse_last_wake_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_wake_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_wake_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_wake_utc = _parse_last_wake_utc(d.pop("LastWakeUtc", UNSET))

        def _parse_last_outcome(data: object) -> None | Unset | WakeOutcomeEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_outcome_type_0 = WakeOutcomeEnum(data)

                return last_outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WakeOutcomeEnum, data)

        last_outcome = _parse_last_outcome(d.pop("LastOutcome", UNSET))

        def _parse_last_wake_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_wake_id = _parse_last_wake_id(d.pop("LastWakeId", UNSET))

        def _parse_held_by_wake_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        held_by_wake_id = _parse_held_by_wake_id(d.pop("HeldByWakeId", UNSET))

        def _parse_held_condition(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        held_condition = _parse_held_condition(d.pop("HeldCondition", UNSET))

        def _parse_held_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        held_item_id = _parse_held_item_id(d.pop("HeldItemId", UNSET))

        def _parse_paused_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        paused_reason = _parse_paused_reason(d.pop("PausedReason", UNSET))

        standing_order = cls(
            id=id,
            tenant_id=tenant_id,
            employee_id=employee_id,
            definition=definition,
            state=state,
            revision=revision,
            origin=origin,
            current_interval_minutes=current_interval_minutes,
            consecutive_failures=consecutive_failures,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            is_held=is_held,
            employee_name=employee_name,
            requested_by_user_id=requested_by_user_id,
            created_by_employee_id=created_by_employee_id,
            next_due_utc=next_due_utc,
            last_wake_utc=last_wake_utc,
            last_outcome=last_outcome,
            last_wake_id=last_wake_id,
            held_by_wake_id=held_by_wake_id,
            held_condition=held_condition,
            held_item_id=held_item_id,
            paused_reason=paused_reason,
        )

        standing_order.additional_properties = d
        return standing_order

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
