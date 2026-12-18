from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_act_decision_enum import AgentActDecisionEnum
from ..models.agent_act_result_enum import AgentActResultEnum
from ..models.enumeration_order_enum import EnumerationOrderEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentActQuery")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "UserId",
    "TurnId",
    "MissionId",
    "LineageId",
    "Tool",
    "Decision",
    "Result",
    "IncludeReads",
    "CreatedAfter",
    "CreatedBefore",
    "Order",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class AgentActQuery:
    """
    Attributes:
        employee_id (None | str | Unset):
        user_id (None | str | Unset):
        turn_id (None | str | Unset):
        mission_id (None | str | Unset):
        lineage_id (None | str | Unset):
        tool (None | str | Unset):
        decision (AgentActDecisionEnum | None | Unset):
        result (AgentActResultEnum | None | Unset):
        include_reads (bool | Unset):
        created_after (datetime.datetime | None | Unset):
        created_before (datetime.datetime | None | Unset):
        order (EnumerationOrderEnum | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    employee_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    tool: None | str | Unset = UNSET
    decision: AgentActDecisionEnum | None | Unset = UNSET
    result: AgentActResultEnum | None | Unset = UNSET
    include_reads: bool | Unset = UNSET
    created_after: datetime.datetime | None | Unset = UNSET
    created_before: datetime.datetime | None | Unset = UNSET
    order: EnumerationOrderEnum | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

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

        tool: None | str | Unset
        if isinstance(self.tool, Unset):
            tool = UNSET
        else:
            tool = self.tool

        decision: None | str | Unset
        if isinstance(self.decision, Unset):
            decision = UNSET
        elif isinstance(self.decision, AgentActDecisionEnum):
            decision = self.decision.value
        else:
            decision = self.decision

        result: None | str | Unset
        if isinstance(self.result, Unset):
            result = UNSET
        elif isinstance(self.result, AgentActResultEnum):
            result = self.result.value
        else:
            result = self.result

        include_reads = self.include_reads

        created_after: None | str | Unset
        if isinstance(self.created_after, Unset):
            created_after = UNSET
        elif isinstance(self.created_after, datetime.datetime):
            created_after = utc_text(self.created_after)
        else:
            created_after = self.created_after

        created_before: None | str | Unset
        if isinstance(self.created_before, Unset):
            created_before = UNSET
        elif isinstance(self.created_before, datetime.datetime):
            created_before = utc_text(self.created_before)
        else:
            created_before = self.created_before

        order: str | Unset = UNSET
        if not isinstance(self.order, Unset):
            order = self.order.value

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if tool is not UNSET:
            field_dict["Tool"] = tool
        if decision is not UNSET:
            field_dict["Decision"] = decision
        if result is not UNSET:
            field_dict["Result"] = result
        if include_reads is not UNSET:
            field_dict["IncludeReads"] = include_reads
        if created_after is not UNSET:
            field_dict["CreatedAfter"] = created_after
        if created_before is not UNSET:
            field_dict["CreatedBefore"] = created_before
        if order is not UNSET:
            field_dict["Order"] = order
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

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

        def _parse_tool(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool = _parse_tool(d.pop("Tool", UNSET))

        def _parse_decision(data: object) -> AgentActDecisionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decision_type_0 = AgentActDecisionEnum(data)

                return decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentActDecisionEnum | None | Unset, data)

        decision = _parse_decision(d.pop("Decision", UNSET))

        def _parse_result(data: object) -> AgentActResultEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                result_type_0 = AgentActResultEnum(data)

                return result_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentActResultEnum | None | Unset, data)

        result = _parse_result(d.pop("Result", UNSET))

        include_reads = d.pop("IncludeReads", UNSET)

        def _parse_created_after(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_after_type_0 = datetime.datetime.fromisoformat(data)

                return created_after_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_after = _parse_created_after(d.pop("CreatedAfter", UNSET))

        def _parse_created_before(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_before_type_0 = datetime.datetime.fromisoformat(data)

                return created_before_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_before = _parse_created_before(d.pop("CreatedBefore", UNSET))

        _order = d.pop("Order", UNSET)
        order: EnumerationOrderEnum | Unset
        if isinstance(_order, Unset):
            order = UNSET
        else:
            order = EnumerationOrderEnum(_order)

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        agent_act_query = cls(
            employee_id=employee_id,
            user_id=user_id,
            turn_id=turn_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            tool=tool,
            decision=decision,
            result=result,
            include_reads=include_reads,
            created_after=created_after,
            created_before=created_before,
            order=order,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        agent_act_query.additional_properties = d
        return agent_act_query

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
