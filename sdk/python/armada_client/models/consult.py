from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.consult_state_enum import ConsultStateEnum
from ..models.duty_enum import DutyEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Consult")

_WIRE_NAMES = camel_names(
    "Id",
    "State",
    "AskerEmployeeId",
    "QuestionText",
    "References",
    "Depth",
    "Hop",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "AskerName",
    "EmployeeName",
    "AskerUserId",
    "AskerConversationId",
    "AskerTurnId",
    "AskerMissionId",
    "ParentConsultId",
    "TaskId",
    "TurnId",
    "AnswerText",
    "ErrorText",
    "InboxItemId",
    "TicketedUtc",
    "StartedUtc",
    "CompletedUtc",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
)


@_attrs_define
class Consult:
    """
    Attributes:
        id (str):
        state (ConsultStateEnum):
        asker_employee_id (str):
        question_text (str):
        references (list[str]):
        depth (int):
        hop (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        asker_name (None | str | Unset):
        employee_name (None | str | Unset):
        asker_user_id (None | str | Unset):
        asker_conversation_id (None | str | Unset):
        asker_turn_id (None | str | Unset):
        asker_mission_id (None | str | Unset):
        parent_consult_id (None | str | Unset):
        task_id (None | str | Unset):
        turn_id (None | str | Unset):
        answer_text (None | str | Unset):
        error_text (None | str | Unset):
        inbox_item_id (None | str | Unset):
        ticketed_utc (datetime.datetime | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
    """

    id: str
    state: ConsultStateEnum
    asker_employee_id: str
    question_text: str
    references: list[str]
    depth: int
    hop: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    asker_name: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    asker_user_id: None | str | Unset = UNSET
    asker_conversation_id: None | str | Unset = UNSET
    asker_turn_id: None | str | Unset = UNSET
    asker_mission_id: None | str | Unset = UNSET
    parent_consult_id: None | str | Unset = UNSET
    task_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    answer_text: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    inbox_item_id: None | str | Unset = UNSET
    ticketed_utc: datetime.datetime | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        state = self.state.value

        asker_employee_id = self.asker_employee_id

        question_text = self.question_text

        references = self.references

        depth = self.depth

        hop = self.hop

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        asker_name: None | str | Unset
        if isinstance(self.asker_name, Unset):
            asker_name = UNSET
        else:
            asker_name = self.asker_name

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        asker_user_id: None | str | Unset
        if isinstance(self.asker_user_id, Unset):
            asker_user_id = UNSET
        else:
            asker_user_id = self.asker_user_id

        asker_conversation_id: None | str | Unset
        if isinstance(self.asker_conversation_id, Unset):
            asker_conversation_id = UNSET
        else:
            asker_conversation_id = self.asker_conversation_id

        asker_turn_id: None | str | Unset
        if isinstance(self.asker_turn_id, Unset):
            asker_turn_id = UNSET
        else:
            asker_turn_id = self.asker_turn_id

        asker_mission_id: None | str | Unset
        if isinstance(self.asker_mission_id, Unset):
            asker_mission_id = UNSET
        else:
            asker_mission_id = self.asker_mission_id

        parent_consult_id: None | str | Unset
        if isinstance(self.parent_consult_id, Unset):
            parent_consult_id = UNSET
        else:
            parent_consult_id = self.parent_consult_id

        task_id: None | str | Unset
        if isinstance(self.task_id, Unset):
            task_id = UNSET
        else:
            task_id = self.task_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        answer_text: None | str | Unset
        if isinstance(self.answer_text, Unset):
            answer_text = UNSET
        else:
            answer_text = self.answer_text

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

        inbox_item_id: None | str | Unset
        if isinstance(self.inbox_item_id, Unset):
            inbox_item_id = UNSET
        else:
            inbox_item_id = self.inbox_item_id

        ticketed_utc: None | str | Unset
        if isinstance(self.ticketed_utc, Unset):
            ticketed_utc = UNSET
        elif isinstance(self.ticketed_utc, datetime.datetime):
            ticketed_utc = utc_text(self.ticketed_utc)
        else:
            ticketed_utc = self.ticketed_utc

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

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

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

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

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "State": state,
                "AskerEmployeeId": asker_employee_id,
                "QuestionText": question_text,
                "References": references,
                "Depth": depth,
                "Hop": hop,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if asker_name is not UNSET:
            field_dict["AskerName"] = asker_name
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if asker_user_id is not UNSET:
            field_dict["AskerUserId"] = asker_user_id
        if asker_conversation_id is not UNSET:
            field_dict["AskerConversationId"] = asker_conversation_id
        if asker_turn_id is not UNSET:
            field_dict["AskerTurnId"] = asker_turn_id
        if asker_mission_id is not UNSET:
            field_dict["AskerMissionId"] = asker_mission_id
        if parent_consult_id is not UNSET:
            field_dict["ParentConsultId"] = parent_consult_id
        if task_id is not UNSET:
            field_dict["TaskId"] = task_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if answer_text is not UNSET:
            field_dict["AnswerText"] = answer_text
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if inbox_item_id is not UNSET:
            field_dict["InboxItemId"] = inbox_item_id
        if ticketed_utc is not UNSET:
            field_dict["TicketedUtc"] = ticketed_utc
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        state = ConsultStateEnum(d.pop("State"))

        asker_employee_id = d.pop("AskerEmployeeId")

        question_text = d.pop("QuestionText")

        references = cast(list[str], d.pop("References"))

        depth = d.pop("Depth")

        hop = d.pop("Hop")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_asker_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asker_name = _parse_asker_name(d.pop("AskerName", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_asker_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asker_user_id = _parse_asker_user_id(d.pop("AskerUserId", UNSET))

        def _parse_asker_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asker_conversation_id = _parse_asker_conversation_id(d.pop("AskerConversationId", UNSET))

        def _parse_asker_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asker_turn_id = _parse_asker_turn_id(d.pop("AskerTurnId", UNSET))

        def _parse_asker_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asker_mission_id = _parse_asker_mission_id(d.pop("AskerMissionId", UNSET))

        def _parse_parent_consult_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_consult_id = _parse_parent_consult_id(d.pop("ParentConsultId", UNSET))

        def _parse_task_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        task_id = _parse_task_id(d.pop("TaskId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_answer_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answer_text = _parse_answer_text(d.pop("AnswerText", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

        def _parse_inbox_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inbox_item_id = _parse_inbox_item_id(d.pop("InboxItemId", UNSET))

        def _parse_ticketed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ticketed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ticketed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ticketed_utc = _parse_ticketed_utc(d.pop("TicketedUtc", UNSET))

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

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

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

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        consult = cls(
            id=id,
            state=state,
            asker_employee_id=asker_employee_id,
            question_text=question_text,
            references=references,
            depth=depth,
            hop=hop,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            asker_name=asker_name,
            employee_name=employee_name,
            asker_user_id=asker_user_id,
            asker_conversation_id=asker_conversation_id,
            asker_turn_id=asker_turn_id,
            asker_mission_id=asker_mission_id,
            parent_consult_id=parent_consult_id,
            task_id=task_id,
            turn_id=turn_id,
            answer_text=answer_text,
            error_text=error_text,
            inbox_item_id=inbox_item_id,
            ticketed_utc=ticketed_utc,
            started_utc=started_utc,
            completed_utc=completed_utc,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        consult.additional_properties = d
        return consult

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
