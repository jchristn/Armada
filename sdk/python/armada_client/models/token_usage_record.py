from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TokenUsageRecord")

_WIRE_NAMES = camel_names(
    "Id",
    "Model",
    "Source",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Estimated",
    "CreatedUtc",
    "TenantId",
    "UserId",
    "Runtime",
    "SourceId",
    "VesselId",
    "CaptainId",
    "HarborId",
    "Provider",
    "AccountKey",
    "HostId",
    "MembershipId",
    "ReportedCost",
    "CostCurrency",
)


@_attrs_define
class TokenUsageRecord:
    """
    Attributes:
        id (str):
        model (str):
        source (str):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        estimated (bool):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        runtime (None | str | Unset):
        source_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        harbor_id (None | str | Unset):
        provider (None | str | Unset):
        account_key (None | str | Unset):
        host_id (None | str | Unset):
        membership_id (None | str | Unset):
        reported_cost (float | None | Unset):
        cost_currency (None | str | Unset):
    """

    id: str
    model: str
    source: str
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    estimated: bool
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    source_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    provider: None | str | Unset = UNSET
    account_key: None | str | Unset = UNSET
    host_id: None | str | Unset = UNSET
    membership_id: None | str | Unset = UNSET
    reported_cost: float | None | Unset = UNSET
    cost_currency: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        model = self.model

        source = self.source

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        estimated = self.estimated

        created_utc = utc_text(self.created_utc)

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

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        source_id: None | str | Unset
        if isinstance(self.source_id, Unset):
            source_id = UNSET
        else:
            source_id = self.source_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        else:
            provider = self.provider

        account_key: None | str | Unset
        if isinstance(self.account_key, Unset):
            account_key = UNSET
        else:
            account_key = self.account_key

        host_id: None | str | Unset
        if isinstance(self.host_id, Unset):
            host_id = UNSET
        else:
            host_id = self.host_id

        membership_id: None | str | Unset
        if isinstance(self.membership_id, Unset):
            membership_id = UNSET
        else:
            membership_id = self.membership_id

        reported_cost: float | None | Unset
        if isinstance(self.reported_cost, Unset):
            reported_cost = UNSET
        else:
            reported_cost = self.reported_cost

        cost_currency: None | str | Unset
        if isinstance(self.cost_currency, Unset):
            cost_currency = UNSET
        else:
            cost_currency = self.cost_currency

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Model": model,
                "Source": source,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Estimated": estimated,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if source_id is not UNSET:
            field_dict["SourceId"] = source_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if account_key is not UNSET:
            field_dict["AccountKey"] = account_key
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if membership_id is not UNSET:
            field_dict["MembershipId"] = membership_id
        if reported_cost is not UNSET:
            field_dict["ReportedCost"] = reported_cost
        if cost_currency is not UNSET:
            field_dict["CostCurrency"] = cost_currency

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        model = d.pop("Model")

        source = d.pop("Source")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        estimated = d.pop("Estimated")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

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

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_id = _parse_source_id(d.pop("SourceId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_account_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_key = _parse_account_key(d.pop("AccountKey", UNSET))

        def _parse_host_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_id = _parse_host_id(d.pop("HostId", UNSET))

        def _parse_membership_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        membership_id = _parse_membership_id(d.pop("MembershipId", UNSET))

        def _parse_reported_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        reported_cost = _parse_reported_cost(d.pop("ReportedCost", UNSET))

        def _parse_cost_currency(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cost_currency = _parse_cost_currency(d.pop("CostCurrency", UNSET))

        token_usage_record = cls(
            id=id,
            model=model,
            source=source,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            estimated=estimated,
            created_utc=created_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            runtime=runtime,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            provider=provider,
            account_key=account_key,
            host_id=host_id,
            membership_id=membership_id,
            reported_cost=reported_cost,
            cost_currency=cost_currency,
        )

        token_usage_record.additional_properties = d
        return token_usage_record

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
