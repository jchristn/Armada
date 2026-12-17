from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_evaluation_report import ModelEvaluationReport
    from ..models.model_profile_sampling import ModelProfileSampling
    from ..models.model_profile_tool_configuration import ModelProfileToolConfiguration


T = TypeVar("T", bound="ModelProfileRevision")

_WIRE_NAMES = camel_names(
    "Id",
    "ProfileId",
    "Sampling",
    "ToolConfiguration",
    "CompatibleWith",
    "FirstSeenUtc",
    "EvaluationIncomplete",
    "TenantId",
    "RuntimeVersion",
    "ModelDigest",
    "EvaluationRunId",
    "EvaluationReport",
)


@_attrs_define
class ModelProfileRevision:
    """
    Attributes:
        id (str):
        profile_id (str):
        sampling (ModelProfileSampling):
        tool_configuration (ModelProfileToolConfiguration):
        compatible_with (list[str]):
        first_seen_utc (datetime.datetime):
        evaluation_incomplete (bool):
        tenant_id (None | str | Unset):
        runtime_version (None | str | Unset):
        model_digest (None | str | Unset):
        evaluation_run_id (None | str | Unset):
        evaluation_report (ModelEvaluationReport | None | Unset):
    """

    id: str
    profile_id: str
    sampling: ModelProfileSampling
    tool_configuration: ModelProfileToolConfiguration
    compatible_with: list[str]
    first_seen_utc: datetime.datetime
    evaluation_incomplete: bool
    tenant_id: None | str | Unset = UNSET
    runtime_version: None | str | Unset = UNSET
    model_digest: None | str | Unset = UNSET
    evaluation_run_id: None | str | Unset = UNSET
    evaluation_report: ModelEvaluationReport | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.model_evaluation_report import ModelEvaluationReport  # noqa: PLC0415

        id = self.id

        profile_id = self.profile_id

        sampling = self.sampling.to_dict()

        tool_configuration = self.tool_configuration.to_dict()

        compatible_with = self.compatible_with

        first_seen_utc = utc_text(self.first_seen_utc)

        evaluation_incomplete = self.evaluation_incomplete

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        runtime_version: None | str | Unset
        if isinstance(self.runtime_version, Unset):
            runtime_version = UNSET
        else:
            runtime_version = self.runtime_version

        model_digest: None | str | Unset
        if isinstance(self.model_digest, Unset):
            model_digest = UNSET
        else:
            model_digest = self.model_digest

        evaluation_run_id: None | str | Unset
        if isinstance(self.evaluation_run_id, Unset):
            evaluation_run_id = UNSET
        else:
            evaluation_run_id = self.evaluation_run_id

        evaluation_report: dict[str, Any] | None | Unset
        if isinstance(self.evaluation_report, Unset):
            evaluation_report = UNSET
        elif isinstance(self.evaluation_report, ModelEvaluationReport):
            evaluation_report = self.evaluation_report.to_dict()
        else:
            evaluation_report = self.evaluation_report

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ProfileId": profile_id,
                "Sampling": sampling,
                "ToolConfiguration": tool_configuration,
                "CompatibleWith": compatible_with,
                "FirstSeenUtc": first_seen_utc,
                "EvaluationIncomplete": evaluation_incomplete,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if runtime_version is not UNSET:
            field_dict["RuntimeVersion"] = runtime_version
        if model_digest is not UNSET:
            field_dict["ModelDigest"] = model_digest
        if evaluation_run_id is not UNSET:
            field_dict["EvaluationRunId"] = evaluation_run_id
        if evaluation_report is not UNSET:
            field_dict["EvaluationReport"] = evaluation_report

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_evaluation_report import ModelEvaluationReport  # noqa: PLC0415
        from ..models.model_profile_sampling import ModelProfileSampling  # noqa: PLC0415
        from ..models.model_profile_tool_configuration import ModelProfileToolConfiguration  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        profile_id = d.pop("ProfileId")

        sampling = ModelProfileSampling.from_dict(d.pop("Sampling"))

        tool_configuration = ModelProfileToolConfiguration.from_dict(d.pop("ToolConfiguration"))

        compatible_with = cast(list[str], d.pop("CompatibleWith"))

        first_seen_utc = datetime.datetime.fromisoformat(d.pop("FirstSeenUtc"))

        evaluation_incomplete = d.pop("EvaluationIncomplete")

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_runtime_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime_version = _parse_runtime_version(d.pop("RuntimeVersion", UNSET))

        def _parse_model_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_digest = _parse_model_digest(d.pop("ModelDigest", UNSET))

        def _parse_evaluation_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluation_run_id = _parse_evaluation_run_id(d.pop("EvaluationRunId", UNSET))

        def _parse_evaluation_report(data: object) -> ModelEvaluationReport | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                evaluation_report_type_0 = ModelEvaluationReport.from_dict(data)

                return evaluation_report_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelEvaluationReport | None | Unset, data)

        evaluation_report = _parse_evaluation_report(d.pop("EvaluationReport", UNSET))

        model_profile_revision = cls(
            id=id,
            profile_id=profile_id,
            sampling=sampling,
            tool_configuration=tool_configuration,
            compatible_with=compatible_with,
            first_seen_utc=first_seen_utc,
            evaluation_incomplete=evaluation_incomplete,
            tenant_id=tenant_id,
            runtime_version=runtime_version,
            model_digest=model_digest,
            evaluation_run_id=evaluation_run_id,
            evaluation_report=evaluation_report,
        )

        model_profile_revision.additional_properties = d
        return model_profile_revision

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
