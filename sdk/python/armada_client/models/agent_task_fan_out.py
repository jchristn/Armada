from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_task_kind_enum import AgentTaskKindEnum
from ..models.fan_out_state_enum import FanOutStateEnum
from ..models.join_policy_enum import JoinPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AgentTaskFanOut")

_WIRE_NAMES = camel_names(
    "Id",
    "Kind",
    "Title",
    "Join",
    "Required",
    "Branches",
    "DeadlineUtc",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "CallerEmployeeId",
    "CallerUserId",
    "CallerConversationId",
    "LineageId",
    "ResultText",
    "CompletedUtc",
)


@_attrs_define
class AgentTaskFanOut:
    """
    Attributes:
        id (str):
        kind (AgentTaskKindEnum):
        title (str):
        join (JoinPolicyEnum):
        required (int):
        branches (int):
        deadline_utc (datetime.datetime):
        state (FanOutStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        caller_employee_id (None | str | Unset):
        caller_user_id (None | str | Unset):
        caller_conversation_id (None | str | Unset):
        lineage_id (None | str | Unset):
        result_text (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    kind: AgentTaskKindEnum
    title: str
    join: JoinPolicyEnum
    required: int
    branches: int
    deadline_utc: datetime.datetime
    state: FanOutStateEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    caller_employee_id: None | str | Unset = UNSET
    caller_user_id: None | str | Unset = UNSET
    caller_conversation_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        kind = self.kind.value

        title = self.title

        join = self.join.value

        required = self.required

        branches = self.branches

        deadline_utc = utc_text(self.deadline_utc)

        state = self.state.value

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

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        result_text: None | str | Unset
        if isinstance(self.result_text, Unset):
            result_text = UNSET
        else:
            result_text = self.result_text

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
                "Id": id,
                "Kind": kind,
                "Title": title,
                "Join": join,
                "Required": required,
                "Branches": branches,
                "DeadlineUtc": deadline_utc,
                "State": state,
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
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        kind = AgentTaskKindEnum(d.pop("Kind"))

        title = d.pop("Title")

        join = JoinPolicyEnum(d.pop("Join"))

        required = d.pop("Required")

        branches = d.pop("Branches")

        deadline_utc = datetime.datetime.fromisoformat(d.pop("DeadlineUtc"))

        state = FanOutStateEnum(d.pop("State"))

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

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_result_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_text = _parse_result_text(d.pop("ResultText", UNSET))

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

        agent_task_fan_out = cls(
            id=id,
            kind=kind,
            title=title,
            join=join,
            required=required,
            branches=branches,
            deadline_utc=deadline_utc,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            caller_employee_id=caller_employee_id,
            caller_user_id=caller_user_id,
            caller_conversation_id=caller_conversation_id,
            lineage_id=lineage_id,
            result_text=result_text,
            completed_utc=completed_utc,
        )

        agent_task_fan_out.additional_properties = d
        return agent_task_fan_out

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
