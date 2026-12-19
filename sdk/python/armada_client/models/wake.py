from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.wake_outcome_enum import WakeOutcomeEnum
from ..models.wake_source_enum import WakeSourceEnum
from ..models.wake_state_enum import WakeStateEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Wake")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "StandingOrderId",
    "EmployeeId",
    "DueUtc",
    "Source",
    "IsPrivate",
    "State",
    "Attempt",
    "TriggerKind",
    "CreatedUtc",
    "LastUpdateUtc",
    "SourceReference",
    "Note",
    "AskedUtc",
    "ConversationId",
    "MissionId",
    "Outcome",
    "Summary",
    "Condition",
    "RequestedNextUtc",
    "ClaimedBy",
    "InboxItemId",
    "TurnId",
    "VoyageId",
    "LineageId",
    "RequestedByUserId",
    "RevisionId",
    "ExecutiveId",
    "ObjectiveId",
    "Duty",
    "LoginId",
    "IntervalMinutes",
    "StartedUtc",
    "EndedUtc",
)


@_attrs_define
class Wake:
    """
    Attributes:
        id (str):
        tenant_id (str):
        standing_order_id (str):
        employee_id (str):
        due_utc (datetime.datetime):
        source (WakeSourceEnum):
        is_private (bool):
        state (WakeStateEnum):
        attempt (int):
        trigger_kind (WorkTriggerKindEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        source_reference (None | str | Unset):
        note (None | str | Unset):
        asked_utc (datetime.datetime | None | Unset):
        conversation_id (None | str | Unset):
        mission_id (None | str | Unset):
        outcome (None | Unset | WakeOutcomeEnum):
        summary (None | str | Unset):
        condition (None | str | Unset):
        requested_next_utc (datetime.datetime | None | Unset):
        claimed_by (None | str | Unset):
        inbox_item_id (None | str | Unset):
        turn_id (None | str | Unset):
        voyage_id (None | str | Unset):
        lineage_id (None | str | Unset):
        requested_by_user_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        login_id (None | str | Unset):
        interval_minutes (int | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        ended_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    standing_order_id: str
    employee_id: str
    due_utc: datetime.datetime
    source: WakeSourceEnum
    is_private: bool
    state: WakeStateEnum
    attempt: int
    trigger_kind: WorkTriggerKindEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    source_reference: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    asked_utc: datetime.datetime | None | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    outcome: None | Unset | WakeOutcomeEnum = UNSET
    summary: None | str | Unset = UNSET
    condition: None | str | Unset = UNSET
    requested_next_utc: datetime.datetime | None | Unset = UNSET
    claimed_by: None | str | Unset = UNSET
    inbox_item_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    requested_by_user_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    login_id: None | str | Unset = UNSET
    interval_minutes: int | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    ended_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        standing_order_id = self.standing_order_id

        employee_id = self.employee_id

        due_utc = utc_text(self.due_utc)

        source = self.source.value

        is_private = self.is_private

        state = self.state.value

        attempt = self.attempt

        trigger_kind = self.trigger_kind.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        source_reference: None | str | Unset
        if isinstance(self.source_reference, Unset):
            source_reference = UNSET
        else:
            source_reference = self.source_reference

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        asked_utc: None | str | Unset
        if isinstance(self.asked_utc, Unset):
            asked_utc = UNSET
        elif isinstance(self.asked_utc, datetime.datetime):
            asked_utc = utc_text(self.asked_utc)
        else:
            asked_utc = self.asked_utc

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        outcome: None | str | Unset
        if isinstance(self.outcome, Unset):
            outcome = UNSET
        elif isinstance(self.outcome, WakeOutcomeEnum):
            outcome = self.outcome.value
        else:
            outcome = self.outcome

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        condition: None | str | Unset
        if isinstance(self.condition, Unset):
            condition = UNSET
        else:
            condition = self.condition

        requested_next_utc: None | str | Unset
        if isinstance(self.requested_next_utc, Unset):
            requested_next_utc = UNSET
        elif isinstance(self.requested_next_utc, datetime.datetime):
            requested_next_utc = utc_text(self.requested_next_utc)
        else:
            requested_next_utc = self.requested_next_utc

        claimed_by: None | str | Unset
        if isinstance(self.claimed_by, Unset):
            claimed_by = UNSET
        else:
            claimed_by = self.claimed_by

        inbox_item_id: None | str | Unset
        if isinstance(self.inbox_item_id, Unset):
            inbox_item_id = UNSET
        else:
            inbox_item_id = self.inbox_item_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        requested_by_user_id: None | str | Unset
        if isinstance(self.requested_by_user_id, Unset):
            requested_by_user_id = UNSET
        else:
            requested_by_user_id = self.requested_by_user_id

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        interval_minutes: int | None | Unset
        if isinstance(self.interval_minutes, Unset):
            interval_minutes = UNSET
        else:
            interval_minutes = self.interval_minutes

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        ended_utc: None | str | Unset
        if isinstance(self.ended_utc, Unset):
            ended_utc = UNSET
        elif isinstance(self.ended_utc, datetime.datetime):
            ended_utc = utc_text(self.ended_utc)
        else:
            ended_utc = self.ended_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "StandingOrderId": standing_order_id,
                "EmployeeId": employee_id,
                "DueUtc": due_utc,
                "Source": source,
                "IsPrivate": is_private,
                "State": state,
                "Attempt": attempt,
                "TriggerKind": trigger_kind,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if source_reference is not UNSET:
            field_dict["SourceReference"] = source_reference
        if note is not UNSET:
            field_dict["Note"] = note
        if asked_utc is not UNSET:
            field_dict["AskedUtc"] = asked_utc
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if outcome is not UNSET:
            field_dict["Outcome"] = outcome
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if condition is not UNSET:
            field_dict["Condition"] = condition
        if requested_next_utc is not UNSET:
            field_dict["RequestedNextUtc"] = requested_next_utc
        if claimed_by is not UNSET:
            field_dict["ClaimedBy"] = claimed_by
        if inbox_item_id is not UNSET:
            field_dict["InboxItemId"] = inbox_item_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if requested_by_user_id is not UNSET:
            field_dict["RequestedByUserId"] = requested_by_user_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if interval_minutes is not UNSET:
            field_dict["IntervalMinutes"] = interval_minutes
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if ended_utc is not UNSET:
            field_dict["EndedUtc"] = ended_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        standing_order_id = d.pop("StandingOrderId")

        employee_id = d.pop("EmployeeId")

        due_utc = datetime.datetime.fromisoformat(d.pop("DueUtc"))

        source = WakeSourceEnum(d.pop("Source"))

        is_private = d.pop("IsPrivate")

        state = WakeStateEnum(d.pop("State"))

        attempt = d.pop("Attempt")

        trigger_kind = WorkTriggerKindEnum(d.pop("TriggerKind"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_source_reference(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_reference = _parse_source_reference(d.pop("SourceReference", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_asked_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                asked_utc_type_0 = datetime.datetime.fromisoformat(data)

                return asked_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        asked_utc = _parse_asked_utc(d.pop("AskedUtc", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_outcome(data: object) -> None | Unset | WakeOutcomeEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                outcome_type_0 = WakeOutcomeEnum(data)

                return outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WakeOutcomeEnum, data)

        outcome = _parse_outcome(d.pop("Outcome", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_condition(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        condition = _parse_condition(d.pop("Condition", UNSET))

        def _parse_requested_next_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                requested_next_utc_type_0 = datetime.datetime.fromisoformat(data)

                return requested_next_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        requested_next_utc = _parse_requested_next_utc(d.pop("RequestedNextUtc", UNSET))

        def _parse_claimed_by(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        claimed_by = _parse_claimed_by(d.pop("ClaimedBy", UNSET))

        def _parse_inbox_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inbox_item_id = _parse_inbox_item_id(d.pop("InboxItemId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_requested_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_user_id = _parse_requested_by_user_id(d.pop("RequestedByUserId", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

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

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_interval_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        interval_minutes = _parse_interval_minutes(d.pop("IntervalMinutes", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_ended_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ended_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ended_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ended_utc = _parse_ended_utc(d.pop("EndedUtc", UNSET))

        wake = cls(
            id=id,
            tenant_id=tenant_id,
            standing_order_id=standing_order_id,
            employee_id=employee_id,
            due_utc=due_utc,
            source=source,
            is_private=is_private,
            state=state,
            attempt=attempt,
            trigger_kind=trigger_kind,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            source_reference=source_reference,
            note=note,
            asked_utc=asked_utc,
            conversation_id=conversation_id,
            mission_id=mission_id,
            outcome=outcome,
            summary=summary,
            condition=condition,
            requested_next_utc=requested_next_utc,
            claimed_by=claimed_by,
            inbox_item_id=inbox_item_id,
            turn_id=turn_id,
            voyage_id=voyage_id,
            lineage_id=lineage_id,
            requested_by_user_id=requested_by_user_id,
            revision_id=revision_id,
            executive_id=executive_id,
            objective_id=objective_id,
            duty=duty,
            login_id=login_id,
            interval_minutes=interval_minutes,
            started_utc=started_utc,
            ended_utc=ended_utc,
        )

        wake.additional_properties = d
        return wake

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
