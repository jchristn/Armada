from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_probe_depth_enum import ModelProbeDepthEnum
from ..models.model_probe_run_status_enum import ModelProbeRunStatusEnum
from ..models.model_probe_target_enum import ModelProbeTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_evaluation_report import ModelEvaluationReport
    from ..models.model_probe_result import ModelProbeResult


T = TypeVar("T", bound="ModelProbeRun")

_WIRE_NAMES = camel_names(
    "Id",
    "TargetKind",
    "Depth",
    "Status",
    "IsEvaluation",
    "ProbeSetVersion",
    "TokenBudget",
    "TokensUsed",
    "PassedCount",
    "FailedCount",
    "CouldNotRunCount",
    "CreatedUtc",
    "LastUpdateUtc",
    "Results",
    "TenantId",
    "UserId",
    "CaptainId",
    "CaptainName",
    "ModelEndpointId",
    "Runtime",
    "RuntimeVersion",
    "ModelProvider",
    "Model",
    "ModelDigest",
    "ConfiguredContextTokens",
    "ServedContextTokens",
    "HarborId",
    "InferenceHost",
    "FailureReason",
    "StartedUtc",
    "CompletedUtc",
    "BatteryRunId",
    "Report",
)


@_attrs_define
class ModelProbeRun:
    """
    Attributes:
        id (str):
        target_kind (ModelProbeTargetEnum):
        depth (ModelProbeDepthEnum):
        status (ModelProbeRunStatusEnum):
        is_evaluation (bool):
        probe_set_version (str):
        token_budget (int):
        tokens_used (int):
        passed_count (int):
        failed_count (int):
        could_not_run_count (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        results (list[ModelProbeResult]):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        runtime (None | str | Unset):
        runtime_version (None | str | Unset):
        model_provider (None | str | Unset):
        model (None | str | Unset):
        model_digest (None | str | Unset):
        configured_context_tokens (int | None | Unset):
        served_context_tokens (int | None | Unset):
        harbor_id (None | str | Unset):
        inference_host (None | str | Unset):
        failure_reason (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        battery_run_id (None | str | Unset):
        report (ModelEvaluationReport | None | Unset):
    """

    id: str
    target_kind: ModelProbeTargetEnum
    depth: ModelProbeDepthEnum
    status: ModelProbeRunStatusEnum
    is_evaluation: bool
    probe_set_version: str
    token_budget: int
    tokens_used: int
    passed_count: int
    failed_count: int
    could_not_run_count: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    results: list[ModelProbeResult]
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    runtime_version: None | str | Unset = UNSET
    model_provider: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    model_digest: None | str | Unset = UNSET
    configured_context_tokens: int | None | Unset = UNSET
    served_context_tokens: int | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    inference_host: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    battery_run_id: None | str | Unset = UNSET
    report: ModelEvaluationReport | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.model_evaluation_report import ModelEvaluationReport  # noqa: PLC0415

        id = self.id

        target_kind = self.target_kind.value

        depth = self.depth.value

        status = self.status.value

        is_evaluation = self.is_evaluation

        probe_set_version = self.probe_set_version

        token_budget = self.token_budget

        tokens_used = self.tokens_used

        passed_count = self.passed_count

        failed_count = self.failed_count

        could_not_run_count = self.could_not_run_count

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        results = []
        for results_item_data in self.results:
            results_item = results_item_data.to_dict()
            results.append(results_item)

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

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        runtime_version: None | str | Unset
        if isinstance(self.runtime_version, Unset):
            runtime_version = UNSET
        else:
            runtime_version = self.runtime_version

        model_provider: None | str | Unset
        if isinstance(self.model_provider, Unset):
            model_provider = UNSET
        else:
            model_provider = self.model_provider

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        model_digest: None | str | Unset
        if isinstance(self.model_digest, Unset):
            model_digest = UNSET
        else:
            model_digest = self.model_digest

        configured_context_tokens: int | None | Unset
        if isinstance(self.configured_context_tokens, Unset):
            configured_context_tokens = UNSET
        else:
            configured_context_tokens = self.configured_context_tokens

        served_context_tokens: int | None | Unset
        if isinstance(self.served_context_tokens, Unset):
            served_context_tokens = UNSET
        else:
            served_context_tokens = self.served_context_tokens

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        inference_host: None | str | Unset
        if isinstance(self.inference_host, Unset):
            inference_host = UNSET
        else:
            inference_host = self.inference_host

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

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

        battery_run_id: None | str | Unset
        if isinstance(self.battery_run_id, Unset):
            battery_run_id = UNSET
        else:
            battery_run_id = self.battery_run_id

        report: dict[str, Any] | None | Unset
        if isinstance(self.report, Unset):
            report = UNSET
        elif isinstance(self.report, ModelEvaluationReport):
            report = self.report.to_dict()
        else:
            report = self.report

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TargetKind": target_kind,
                "Depth": depth,
                "Status": status,
                "IsEvaluation": is_evaluation,
                "ProbeSetVersion": probe_set_version,
                "TokenBudget": token_budget,
                "TokensUsed": tokens_used,
                "PassedCount": passed_count,
                "FailedCount": failed_count,
                "CouldNotRunCount": could_not_run_count,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Results": results,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if runtime_version is not UNSET:
            field_dict["RuntimeVersion"] = runtime_version
        if model_provider is not UNSET:
            field_dict["ModelProvider"] = model_provider
        if model is not UNSET:
            field_dict["Model"] = model
        if model_digest is not UNSET:
            field_dict["ModelDigest"] = model_digest
        if configured_context_tokens is not UNSET:
            field_dict["ConfiguredContextTokens"] = configured_context_tokens
        if served_context_tokens is not UNSET:
            field_dict["ServedContextTokens"] = served_context_tokens
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if inference_host is not UNSET:
            field_dict["InferenceHost"] = inference_host
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if battery_run_id is not UNSET:
            field_dict["BatteryRunId"] = battery_run_id
        if report is not UNSET:
            field_dict["Report"] = report

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_evaluation_report import ModelEvaluationReport  # noqa: PLC0415
        from ..models.model_probe_result import ModelProbeResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        target_kind = ModelProbeTargetEnum(d.pop("TargetKind"))

        depth = ModelProbeDepthEnum(d.pop("Depth"))

        status = ModelProbeRunStatusEnum(d.pop("Status"))

        is_evaluation = d.pop("IsEvaluation")

        probe_set_version = d.pop("ProbeSetVersion")

        token_budget = d.pop("TokenBudget")

        tokens_used = d.pop("TokensUsed")

        passed_count = d.pop("PassedCount")

        failed_count = d.pop("FailedCount")

        could_not_run_count = d.pop("CouldNotRunCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        results = []
        _results = d.pop("Results")
        for results_item_data in _results:
            results_item = ModelProbeResult.from_dict(results_item_data)

            results.append(results_item)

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

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_runtime_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime_version = _parse_runtime_version(d.pop("RuntimeVersion", UNSET))

        def _parse_model_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_provider = _parse_model_provider(d.pop("ModelProvider", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_model_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_digest = _parse_model_digest(d.pop("ModelDigest", UNSET))

        def _parse_configured_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        configured_context_tokens = _parse_configured_context_tokens(d.pop("ConfiguredContextTokens", UNSET))

        def _parse_served_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        served_context_tokens = _parse_served_context_tokens(d.pop("ServedContextTokens", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_inference_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inference_host = _parse_inference_host(d.pop("InferenceHost", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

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

        def _parse_battery_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        battery_run_id = _parse_battery_run_id(d.pop("BatteryRunId", UNSET))

        def _parse_report(data: object) -> ModelEvaluationReport | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                report_type_0 = ModelEvaluationReport.from_dict(data)

                return report_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelEvaluationReport | None | Unset, data)

        report = _parse_report(d.pop("Report", UNSET))

        model_probe_run = cls(
            id=id,
            target_kind=target_kind,
            depth=depth,
            status=status,
            is_evaluation=is_evaluation,
            probe_set_version=probe_set_version,
            token_budget=token_budget,
            tokens_used=tokens_used,
            passed_count=passed_count,
            failed_count=failed_count,
            could_not_run_count=could_not_run_count,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            results=results,
            tenant_id=tenant_id,
            user_id=user_id,
            captain_id=captain_id,
            captain_name=captain_name,
            model_endpoint_id=model_endpoint_id,
            runtime=runtime,
            runtime_version=runtime_version,
            model_provider=model_provider,
            model=model,
            model_digest=model_digest,
            configured_context_tokens=configured_context_tokens,
            served_context_tokens=served_context_tokens,
            harbor_id=harbor_id,
            inference_host=inference_host,
            failure_reason=failure_reason,
            started_utc=started_utc,
            completed_utc=completed_utc,
            battery_run_id=battery_run_id,
            report=report,
        )

        model_probe_run.additional_properties = d
        return model_probe_run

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
