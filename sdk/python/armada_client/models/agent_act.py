from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_act_decision_enum import AgentActDecisionEnum
from ..models.agent_act_result_enum import AgentActResultEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentAct")

_WIRE_NAMES = camel_names(
    "Id",
    "Tool",
    "ReadOnly",
    "Decision",
    "Result",
    "CreatedUtc",
    "TenantId",
    "EmployeeId",
    "PeerId",
    "UserId",
    "RunTokenId",
    "TurnId",
    "MissionId",
    "LineageId",
    "AuthorityItemId",
    "ProposalId",
    "ErrorCode",
    "SubjectId",
    "Summary",
    "DurationMs",
)


@_attrs_define
class AgentAct:
    """
    Attributes:
        id (str):
        tool (str):
        read_only (bool):
        decision (AgentActDecisionEnum):
        result (AgentActResultEnum):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        employee_id (None | str | Unset):
        peer_id (None | str | Unset):
        user_id (None | str | Unset):
        run_token_id (None | str | Unset):
        turn_id (None | str | Unset):
        mission_id (None | str | Unset):
        lineage_id (None | str | Unset):
        authority_item_id (None | str | Unset):
        proposal_id (None | str | Unset):
        error_code (None | str | Unset):
        subject_id (None | str | Unset):
        summary (None | str | Unset):
        duration_ms (int | None | Unset):
    """

    id: str
    tool: str
    read_only: bool
    decision: AgentActDecisionEnum
    result: AgentActResultEnum
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    peer_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    run_token_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    authority_item_id: None | str | Unset = UNSET
    proposal_id: None | str | Unset = UNSET
    error_code: None | str | Unset = UNSET
    subject_id: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tool = self.tool

        read_only = self.read_only

        decision = self.decision.value

        result = self.result.value

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        peer_id: None | str | Unset
        if isinstance(self.peer_id, Unset):
            peer_id = UNSET
        else:
            peer_id = self.peer_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        run_token_id: None | str | Unset
        if isinstance(self.run_token_id, Unset):
            run_token_id = UNSET
        else:
            run_token_id = self.run_token_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        authority_item_id: None | str | Unset
        if isinstance(self.authority_item_id, Unset):
            authority_item_id = UNSET
        else:
            authority_item_id = self.authority_item_id

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        error_code: None | str | Unset
        if isinstance(self.error_code, Unset):
            error_code = UNSET
        else:
            error_code = self.error_code

        subject_id: None | str | Unset
        if isinstance(self.subject_id, Unset):
            subject_id = UNSET
        else:
            subject_id = self.subject_id

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Tool": tool,
                "ReadOnly": read_only,
                "Decision": decision,
                "Result": result,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if peer_id is not UNSET:
            field_dict["PeerId"] = peer_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if run_token_id is not UNSET:
            field_dict["RunTokenId"] = run_token_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if authority_item_id is not UNSET:
            field_dict["AuthorityItemId"] = authority_item_id
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id
        if error_code is not UNSET:
            field_dict["ErrorCode"] = error_code
        if subject_id is not UNSET:
            field_dict["SubjectId"] = subject_id
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tool = d.pop("Tool")

        read_only = d.pop("ReadOnly")

        decision = AgentActDecisionEnum(d.pop("Decision"))

        result = AgentActResultEnum(d.pop("Result"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_peer_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        peer_id = _parse_peer_id(d.pop("PeerId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_run_token_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_token_id = _parse_run_token_id(d.pop("RunTokenId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_authority_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        authority_item_id = _parse_authority_item_id(d.pop("AuthorityItemId", UNSET))

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        def _parse_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_code = _parse_error_code(d.pop("ErrorCode", UNSET))

        def _parse_subject_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_id = _parse_subject_id(d.pop("SubjectId", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        agent_act = cls(
            id=id,
            tool=tool,
            read_only=read_only,
            decision=decision,
            result=result,
            created_utc=created_utc,
            tenant_id=tenant_id,
            employee_id=employee_id,
            peer_id=peer_id,
            user_id=user_id,
            run_token_id=run_token_id,
            turn_id=turn_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            authority_item_id=authority_item_id,
            proposal_id=proposal_id,
            error_code=error_code,
            subject_id=subject_id,
            summary=summary,
            duration_ms=duration_ms,
        )

        agent_act.additional_properties = d
        return agent_act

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
