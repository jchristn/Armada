from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..models.cli_permission_decision_source_enum import CliPermissionDecisionSourceEnum
from ..models.cli_permission_request_status_enum import CliPermissionRequestStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CliPermissionRequest")

_WIRE_NAMES = camel_names(
    "Id",
    "Runtime",
    "ToolName",
    "InputText",
    "SummaryText",
    "Status",
    "ExpiresUtc",
    "CreatedUtc",
    "LastUpdateUtc",
    "CanDecide",
    "CanRemember",
    "CanAllowForConversation",
    "TimeoutDecision",
    "TenantId",
    "UserId",
    "CaptainId",
    "MissionId",
    "VoyageId",
    "VesselId",
    "ConversationId",
    "MessageId",
    "SuggestedRule",
    "DecisionSource",
    "RuleId",
    "DecidedByUserId",
    "DecisionMessage",
    "DecidedUtc",
    "ParkedUtc",
    "AppliedUtc",
    "EmployeeId",
    "ExecutiveId",
    "CaptainName",
    "VesselName",
    "MissionTitle",
    "ConversationTitle",
)


@_attrs_define
class CliPermissionRequest:
    """
    Attributes:
        id (str):
        runtime (AgentRuntimeEnum):
        tool_name (str):
        input_text (str):
        summary_text (str):
        status (CliPermissionRequestStatusEnum):
        expires_utc (datetime.datetime):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        can_decide (bool):
        can_remember (bool):
        can_allow_for_conversation (bool):
        timeout_decision (ApprovalTimeoutDecisionEnum | None | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        captain_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        conversation_id (None | str | Unset):
        message_id (None | str | Unset):
        suggested_rule (None | str | Unset):
        decision_source (CliPermissionDecisionSourceEnum | None | Unset):
        rule_id (None | str | Unset):
        decided_by_user_id (None | str | Unset):
        decision_message (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
        parked_utc (datetime.datetime | None | Unset):
        applied_utc (datetime.datetime | None | Unset):
        employee_id (None | str | Unset):
        executive_id (None | str | Unset):
        captain_name (None | str | Unset):
        vessel_name (None | str | Unset):
        mission_title (None | str | Unset):
        conversation_title (None | str | Unset):
    """

    id: str
    runtime: AgentRuntimeEnum
    tool_name: str
    input_text: str
    summary_text: str
    status: CliPermissionRequestStatusEnum
    expires_utc: datetime.datetime
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    can_decide: bool
    can_remember: bool
    can_allow_for_conversation: bool
    timeout_decision: ApprovalTimeoutDecisionEnum | None | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    message_id: None | str | Unset = UNSET
    suggested_rule: None | str | Unset = UNSET
    decision_source: CliPermissionDecisionSourceEnum | None | Unset = UNSET
    rule_id: None | str | Unset = UNSET
    decided_by_user_id: None | str | Unset = UNSET
    decision_message: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    parked_utc: datetime.datetime | None | Unset = UNSET
    applied_utc: datetime.datetime | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    mission_title: None | str | Unset = UNSET
    conversation_title: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        runtime = self.runtime.value

        tool_name = self.tool_name

        input_text = self.input_text

        summary_text = self.summary_text

        status = self.status.value

        expires_utc = utc_text(self.expires_utc)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        can_decide = self.can_decide

        can_remember = self.can_remember

        can_allow_for_conversation = self.can_allow_for_conversation

        timeout_decision: None | str | Unset
        if isinstance(self.timeout_decision, Unset):
            timeout_decision = UNSET
        elif isinstance(self.timeout_decision, ApprovalTimeoutDecisionEnum):
            timeout_decision = self.timeout_decision.value
        else:
            timeout_decision = self.timeout_decision

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        suggested_rule: None | str | Unset
        if isinstance(self.suggested_rule, Unset):
            suggested_rule = UNSET
        else:
            suggested_rule = self.suggested_rule

        decision_source: None | str | Unset
        if isinstance(self.decision_source, Unset):
            decision_source = UNSET
        elif isinstance(self.decision_source, CliPermissionDecisionSourceEnum):
            decision_source = self.decision_source.value
        else:
            decision_source = self.decision_source

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        decided_by_user_id: None | str | Unset
        if isinstance(self.decided_by_user_id, Unset):
            decided_by_user_id = UNSET
        else:
            decided_by_user_id = self.decided_by_user_id

        decision_message: None | str | Unset
        if isinstance(self.decision_message, Unset):
            decision_message = UNSET
        else:
            decision_message = self.decision_message

        decided_utc: None | str | Unset
        if isinstance(self.decided_utc, Unset):
            decided_utc = UNSET
        elif isinstance(self.decided_utc, datetime.datetime):
            decided_utc = utc_text(self.decided_utc)
        else:
            decided_utc = self.decided_utc

        parked_utc: None | str | Unset
        if isinstance(self.parked_utc, Unset):
            parked_utc = UNSET
        elif isinstance(self.parked_utc, datetime.datetime):
            parked_utc = utc_text(self.parked_utc)
        else:
            parked_utc = self.parked_utc

        applied_utc: None | str | Unset
        if isinstance(self.applied_utc, Unset):
            applied_utc = UNSET
        elif isinstance(self.applied_utc, datetime.datetime):
            applied_utc = utc_text(self.applied_utc)
        else:
            applied_utc = self.applied_utc

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        conversation_title: None | str | Unset
        if isinstance(self.conversation_title, Unset):
            conversation_title = UNSET
        else:
            conversation_title = self.conversation_title

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Runtime": runtime,
                "ToolName": tool_name,
                "InputText": input_text,
                "SummaryText": summary_text,
                "Status": status,
                "ExpiresUtc": expires_utc,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "CanDecide": can_decide,
                "CanRemember": can_remember,
                "CanAllowForConversation": can_allow_for_conversation,
            }
        )
        if timeout_decision is not UNSET:
            field_dict["TimeoutDecision"] = timeout_decision
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if suggested_rule is not UNSET:
            field_dict["SuggestedRule"] = suggested_rule
        if decision_source is not UNSET:
            field_dict["DecisionSource"] = decision_source
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if decided_by_user_id is not UNSET:
            field_dict["DecidedByUserId"] = decided_by_user_id
        if decision_message is not UNSET:
            field_dict["DecisionMessage"] = decision_message
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc
        if parked_utc is not UNSET:
            field_dict["ParkedUtc"] = parked_utc
        if applied_utc is not UNSET:
            field_dict["AppliedUtc"] = applied_utc
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if conversation_title is not UNSET:
            field_dict["ConversationTitle"] = conversation_title

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        tool_name = d.pop("ToolName")

        input_text = d.pop("InputText")

        summary_text = d.pop("SummaryText")

        status = CliPermissionRequestStatusEnum(d.pop("Status"))

        expires_utc = datetime.datetime.fromisoformat(d.pop("ExpiresUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        can_decide = d.pop("CanDecide")

        can_remember = d.pop("CanRemember")

        can_allow_for_conversation = d.pop("CanAllowForConversation")

        def _parse_timeout_decision(data: object) -> ApprovalTimeoutDecisionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                timeout_decision_type_0 = ApprovalTimeoutDecisionEnum(data)

                return timeout_decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ApprovalTimeoutDecisionEnum | None | Unset, data)

        timeout_decision = _parse_timeout_decision(d.pop("TimeoutDecision", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_suggested_rule(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_rule = _parse_suggested_rule(d.pop("SuggestedRule", UNSET))

        def _parse_decision_source(data: object) -> CliPermissionDecisionSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decision_source_type_0 = CliPermissionDecisionSourceEnum(data)

                return decision_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionDecisionSourceEnum | None | Unset, data)

        decision_source = _parse_decision_source(d.pop("DecisionSource", UNSET))

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_decided_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decided_by_user_id = _parse_decided_by_user_id(d.pop("DecidedByUserId", UNSET))

        def _parse_decision_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decision_message = _parse_decision_message(d.pop("DecisionMessage", UNSET))

        def _parse_decided_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decided_utc_type_0 = datetime.datetime.fromisoformat(data)

                return decided_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        decided_utc = _parse_decided_utc(d.pop("DecidedUtc", UNSET))

        def _parse_parked_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                parked_utc_type_0 = datetime.datetime.fromisoformat(data)

                return parked_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        parked_utc = _parse_parked_utc(d.pop("ParkedUtc", UNSET))

        def _parse_applied_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                applied_utc_type_0 = datetime.datetime.fromisoformat(data)

                return applied_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        applied_utc = _parse_applied_utc(d.pop("AppliedUtc", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_conversation_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_title = _parse_conversation_title(d.pop("ConversationTitle", UNSET))

        cli_permission_request = cls(
            id=id,
            runtime=runtime,
            tool_name=tool_name,
            input_text=input_text,
            summary_text=summary_text,
            status=status,
            expires_utc=expires_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            can_decide=can_decide,
            can_remember=can_remember,
            can_allow_for_conversation=can_allow_for_conversation,
            timeout_decision=timeout_decision,
            tenant_id=tenant_id,
            user_id=user_id,
            captain_id=captain_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            conversation_id=conversation_id,
            message_id=message_id,
            suggested_rule=suggested_rule,
            decision_source=decision_source,
            rule_id=rule_id,
            decided_by_user_id=decided_by_user_id,
            decision_message=decision_message,
            decided_utc=decided_utc,
            parked_utc=parked_utc,
            applied_utc=applied_utc,
            employee_id=employee_id,
            executive_id=executive_id,
            captain_name=captain_name,
            vessel_name=vessel_name,
            mission_title=mission_title,
            conversation_title=conversation_title,
        )

        cli_permission_request.additional_properties = d
        return cli_permission_request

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
