from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_task_caller_kind_enum import AgentTaskCallerKindEnum
from ..models.agent_task_kind_enum import AgentTaskKindEnum
from ..models.agent_task_state_enum import AgentTaskStateEnum
from ..models.duty_enum import DutyEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentTask")

_WIRE_NAMES = camel_names(
    "Id",
    "Kind",
    "State",
    "CallerKind",
    "Title",
    "Hop",
    "Depth",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "CallerEmployeeId",
    "CallerUserId",
    "CallerConversationId",
    "ContextId",
    "Instructions",
    "VesselId",
    "VoyageId",
    "MissionId",
    "ConversationId",
    "InboxItemId",
    "TurnId",
    "ParentTaskId",
    "ResultText",
    "ErrorText",
    "RequestKey",
    "CompletedUtc",
    "FanOutId",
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
class AgentTask:
    """
    Attributes:
        id (str):
        kind (AgentTaskKindEnum):
        state (AgentTaskStateEnum):
        caller_kind (AgentTaskCallerKindEnum):
        title (str):
        hop (int):
        depth (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        caller_employee_id (None | str | Unset):
        caller_user_id (None | str | Unset):
        caller_conversation_id (None | str | Unset):
        context_id (None | str | Unset):
        instructions (None | str | Unset):
        vessel_id (None | str | Unset):
        voyage_id (None | str | Unset):
        mission_id (None | str | Unset):
        conversation_id (None | str | Unset):
        inbox_item_id (None | str | Unset):
        turn_id (None | str | Unset):
        parent_task_id (None | str | Unset):
        result_text (None | str | Unset):
        error_text (None | str | Unset):
        request_key (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
        fan_out_id (None | str | Unset):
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
    kind: AgentTaskKindEnum
    state: AgentTaskStateEnum
    caller_kind: AgentTaskCallerKindEnum
    title: str
    hop: int
    depth: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    caller_employee_id: None | str | Unset = UNSET
    caller_user_id: None | str | Unset = UNSET
    caller_conversation_id: None | str | Unset = UNSET
    context_id: None | str | Unset = UNSET
    instructions: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    inbox_item_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    parent_task_id: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    request_key: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    fan_out_id: None | str | Unset = UNSET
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

        kind = self.kind.value

        state = self.state.value

        caller_kind = self.caller_kind.value

        title = self.title

        hop = self.hop

        depth = self.depth

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        caller_employee_id: None | str | Unset
        if isinstance(self.caller_employee_id, Unset):
            caller_employee_id = UNSET
        else:
            caller_employee_id = self.caller_employee_id

        caller_user_id: None | str | Unset
        if isinstance(self.caller_user_id, Unset):
            caller_user_id = UNSET
        else:
            caller_user_id = self.caller_user_id

        caller_conversation_id: None | str | Unset
        if isinstance(self.caller_conversation_id, Unset):
            caller_conversation_id = UNSET
        else:
            caller_conversation_id = self.caller_conversation_id

        context_id: None | str | Unset
        if isinstance(self.context_id, Unset):
            context_id = UNSET
        else:
            context_id = self.context_id

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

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

        parent_task_id: None | str | Unset
        if isinstance(self.parent_task_id, Unset):
            parent_task_id = UNSET
        else:
            parent_task_id = self.parent_task_id

        result_text: None | str | Unset
        if isinstance(self.result_text, Unset):
            result_text = UNSET
        else:
            result_text = self.result_text

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

        request_key: None | str | Unset
        if isinstance(self.request_key, Unset):
            request_key = UNSET
        else:
            request_key = self.request_key

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        fan_out_id: None | str | Unset
        if isinstance(self.fan_out_id, Unset):
            fan_out_id = UNSET
        else:
            fan_out_id = self.fan_out_id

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
                "Kind": kind,
                "State": state,
                "CallerKind": caller_kind,
                "Title": title,
                "Hop": hop,
                "Depth": depth,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if caller_employee_id is not UNSET:
            field_dict["CallerEmployeeId"] = caller_employee_id
        if caller_user_id is not UNSET:
            field_dict["CallerUserId"] = caller_user_id
        if caller_conversation_id is not UNSET:
            field_dict["CallerConversationId"] = caller_conversation_id
        if context_id is not UNSET:
            field_dict["ContextId"] = context_id
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if inbox_item_id is not UNSET:
            field_dict["InboxItemId"] = inbox_item_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if parent_task_id is not UNSET:
            field_dict["ParentTaskId"] = parent_task_id
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if request_key is not UNSET:
            field_dict["RequestKey"] = request_key
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if fan_out_id is not UNSET:
            field_dict["FanOutId"] = fan_out_id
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

        kind = AgentTaskKindEnum(d.pop("Kind"))

        state = AgentTaskStateEnum(d.pop("State"))

        caller_kind = AgentTaskCallerKindEnum(d.pop("CallerKind"))

        title = d.pop("Title")

        hop = d.pop("Hop")

        depth = d.pop("Depth")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_caller_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        caller_employee_id = _parse_caller_employee_id(d.pop("CallerEmployeeId", UNSET))

        def _parse_caller_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        caller_user_id = _parse_caller_user_id(d.pop("CallerUserId", UNSET))

        def _parse_caller_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        caller_conversation_id = _parse_caller_conversation_id(d.pop("CallerConversationId", UNSET))

        def _parse_context_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        context_id = _parse_context_id(d.pop("ContextId", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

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

        def _parse_parent_task_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_task_id = _parse_parent_task_id(d.pop("ParentTaskId", UNSET))

        def _parse_result_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_text = _parse_result_text(d.pop("ResultText", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

        def _parse_request_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_key = _parse_request_key(d.pop("RequestKey", UNSET))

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

        def _parse_fan_out_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fan_out_id = _parse_fan_out_id(d.pop("FanOutId", UNSET))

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

        agent_task = cls(
            id=id,
            kind=kind,
            state=state,
            caller_kind=caller_kind,
            title=title,
            hop=hop,
            depth=depth,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            caller_employee_id=caller_employee_id,
            caller_user_id=caller_user_id,
            caller_conversation_id=caller_conversation_id,
            context_id=context_id,
            instructions=instructions,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            conversation_id=conversation_id,
            inbox_item_id=inbox_item_id,
            turn_id=turn_id,
            parent_task_id=parent_task_id,
            result_text=result_text,
            error_text=error_text,
            request_key=request_key,
            completed_utc=completed_utc,
            fan_out_id=fan_out_id,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        agent_task.additional_properties = d
        return agent_task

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
