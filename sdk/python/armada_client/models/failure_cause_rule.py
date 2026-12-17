from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.failure_cause_enum import FailureCauseEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.failure_cause_rule_match import FailureCauseRuleMatch


T = TypeVar("T", bound="FailureCauseRule")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Priority",
    "Enabled",
    "IsBuiltIn",
    "Match",
    "Cause",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Description",
    "CreatedByUserId",
)


@_attrs_define
class FailureCauseRule:
    """
    Attributes:
        id (str):
        name (str):
        priority (int):
        enabled (bool):
        is_built_in (bool):
        match (FailureCauseRuleMatch):
        cause (FailureCauseEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        description (None | str | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    name: str
    priority: int
    enabled: bool
    is_built_in: bool
    match: FailureCauseRuleMatch
    cause: FailureCauseEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        priority = self.priority

        enabled = self.enabled

        is_built_in = self.is_built_in

        match = self.match.to_dict()

        cause = self.cause.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Priority": priority,
                "Enabled": enabled,
                "IsBuiltIn": is_built_in,
                "Match": match,
                "Cause": cause,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if description is not UNSET:
            field_dict["Description"] = description
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.failure_cause_rule_match import FailureCauseRuleMatch  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        priority = d.pop("Priority")

        enabled = d.pop("Enabled")

        is_built_in = d.pop("IsBuiltIn")

        match = FailureCauseRuleMatch.from_dict(d.pop("Match"))

        cause = FailureCauseEnum(d.pop("Cause"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        failure_cause_rule = cls(
            id=id,
            name=name,
            priority=priority,
            enabled=enabled,
            is_built_in=is_built_in,
            match=match,
            cause=cause,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            description=description,
            created_by_user_id=created_by_user_id,
        )

        failure_cause_rule.additional_properties = d
        return failure_cause_rule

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
